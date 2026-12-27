using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Identity;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using MediatR;

namespace Application.Features.EngineeringSupervision.Approvals.Commands.Decide
{
    /// <summary>
    /// توقيع إلكتروني بقرار صاحبه. الرفض يعيد الوثيقة إلى من أعدّها، وآخر موافقة تؤرشفها بأثرها على العقد في الحفظ نفسه إن لم
    /// ينقصها شيء (صورة يوقّعها من هو خارج النظام). تواقيع الخطوة الواحدة قد تصل في اللحظة نفسها: يُحفظ أحدها ويُعاد الباقي على
    /// النسخة الجديدة بعد مهلة عشوائية قصيرة، فلا يُرفض توقيع صحيح ولا تبقى وثيقة اكتملت تواقيعها معلّقة.
    /// </summary>
    public class DecideSupervisionApprovalCommandHandler : IRequestHandler<DecideSupervisionApprovalCommand, SupervisionDocumentDto>
    {
        private const int MaxAttempts = 15;

        private readonly ISupervisionApprovalService _approvals;
        private readonly ISupervisionDocumentService _service;
        private readonly IUserSignatureService _signatures;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionApprovalSupport _support;
        private readonly SupervisionDocumentArchiver _archiver;
        private readonly SupervisionKit _kit;

        public DecideSupervisionApprovalCommandHandler(ISupervisionApprovalService approvals, ISupervisionDocumentService service, IUserSignatureService signatures,
            SupervisionDocumentSupport documents, SupervisionApprovalSupport support, SupervisionDocumentArchiver archiver, SupervisionKit kit)
        {
            _approvals = approvals;
            _service = service;
            _signatures = signatures;
            _documents = documents;
            _support = support;
            _archiver = archiver;
            _kit = kit;
        }

        public async Task<SupervisionDocumentDto> Handle(DecideSupervisionApprovalCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await DecideAsync(request, viewer);
                }
                catch (SupervisionConflictException) when (attempt < MaxAttempts)
                {
                    _service.Forget();
                    await Task.Delay(Random.Shared.Next(10, 40) * attempt, ct);
                }
            }
        }

        private async Task<SupervisionDocumentDto> DecideAsync(DecideSupervisionApprovalCommand request, Viewer viewer)
        {
            var documentId = await _approvals.GetDocumentIdAsync(request.Id)
                ?? throw new KeyNotFoundException("هذا التوقيع لم يعد مطلوباً: سُحبت الوثيقة أو أُعيد إرسالها — أعد تحميل الصفحة");
            var document = await _documents.LoadAsync(documentId, viewer);
            SupervisionRules.EnsureOpen(document.Project);
            var row = Row(document, request.Id, viewer);
            var capacity = SupervisionSigningRules.Capacity(row.Kind, row.Role, row.Title);
            if (request.Dto.DeductionAmount != null && !SupervisionSigningRules.IsClearance(document.Kind, row.Role))
                throw new InvalidOperationException("الحسم يُكتب في مخالصات أقسام محضر الاستلام المؤقت وحدها");

            var now = DateTime.Now;
            var step = row.SortOrder;
            row.Decision = (SupervisionApprovalDecision)request.Dto.Decision;
            row.DecidedAt = now;
            row.Note = SupervisionRules.Clean(request.Dto.Note);
            row.DeductionAmount = request.Dto.DeductionAmount;
            row.SignatureId = await _signatures.GetCurrentIdAsync(viewer.Id);
            if (row.Kind == SupervisionApprovalKind.Position) (row.UserId, row.Title) = (viewer.Id, viewer.User.Role?.Name);
            document.UpdatedAt = now;

            if (row.Decision == SupervisionApprovalDecision.Rejected)
            {
                document.Status = SupervisionDocumentStatus.Rejected;
                document.StatusReason = row.Note;
                await _service.UpdateAsync(document);
                await LogAsync(document, row, SupervisionLogAction.Rejected, "رفض", capacity);
                await NotifyPreparerAsync(document, viewer, now, "رُفضت وثيقة إشراف أعددتها", $"{capacity}: {row.Note}");
                return await _documents.HeaderAsync(document.Id, viewer);
            }

            var next = SupervisionSigningRules.CurrentStep(document.Approvals);
            var blocked = next != null ? null
                : SupervisionDocumentRules.ArchiveProblem(await _documents.FactsAsync(document) with { PendingSignatures = 0 });
            var archive = next == null && blocked == null;
            if (archive) await _archiver.ApplyAsync(document, now);
            await _service.UpdateAsync(document);
            await LogAsync(document, row, SupervisionLogAction.Approved, "وقّع", capacity);

            if (next != null && next != step) await _support.NotifyStepAsync(document, viewer, now);
            if (archive)
            {
                await _archiver.AnnounceAsync(document, viewer, now);
                await NotifyPreparerAsync(document, viewer, now, "اعتُمدت وثيقة إشراف أعددتها", "اكتملت تواقيعها وأُرشفت");
            }
            else if (blocked != null)
            {
                await NotifyPreparerAsync(document, viewer, now, "اكتملت تواقيع وثيقة إشراف أعددتها", $"بقي لأرشفتها: {blocked}");
            }
            return await _documents.HeaderAsync(document.Id, viewer);
        }

        /// <summary>سطره، وهو ينتظر، وقد جاء دوره</summary>
        private static SupervisionApproval Row(SupervisionDocument document, int id, Viewer viewer)
        {
            var row = document.Approvals.First(a => a.Id == id);
            var capacity = SupervisionSigningRules.Capacity(row.Kind, row.Role, row.Title);
            if (!SupervisionSigningRules.IsSignerOf(row.Kind, row.Role, row.UserId, viewer))
                throw new UnauthorizedAccessException(row.Kind == SupervisionApprovalKind.Membership
                    ? "هذا توقيع عضو في اللجنة — يوقّعه صاحبه وحده"
                    : $"لا تملك صلاحية التوقيع بصفة «{capacity}»");
            if (document.Status != SupervisionDocumentStatus.PendingSignatures)
                throw new InvalidOperationException($"الوثيقة {SupervisionRules.Name(document.Status)} — لا تُوقَّع الآن");
            if (row.Decision != SupervisionApprovalDecision.Pending)
                throw new InvalidOperationException($"وُقّع هذا السطر مسبقاً: {SupervisionRules.Name(row.Decision!.Value)}");
            if (row.SortOrder != SupervisionSigningRules.CurrentStep(document.Approvals))
                throw new InvalidOperationException("لم يحن دور هذا التوقيع — تسبقه تواقيع لم تكتمل");
            return row;
        }

        private Task LogAsync(SupervisionDocument document, SupervisionApproval row, SupervisionLogAction action, string verb, string capacity) =>
            _documents.LogAsync(document, action, verb, string.Join("\n", new[]
            {
                $"بصفة: {capacity}",
                row.Decision == SupervisionApprovalDecision.ApprovedWithNotes ? "القرار: موافق بملاحظات" : null,
                row.Note is string note ? $"{(row.Decision == SupervisionApprovalDecision.Rejected ? "السبب" : "الملاحظة")}: {note}" : null,
                row.DeductionAmount is decimal deduction ? $"الحسم: {SupervisionChanges.Number(deduction)}" : null
            }.Where(x => x != null)));

        /// <summary>من أعدّها، وإلا من يعدّل نوعها إن أُوقف حسابه</summary>
        private async Task NotifyPreparerAsync(SupervisionDocument document, Viewer viewer, DateTime now, string title, string message)
        {
            var recipients = await _kit.FollowerOrHoldersAsync(document.CreatedByUserId, document.Project.BranchId, SupervisionDocumentRules.PermissionsOf(document.Kind).Edit);
            await _kit.NotifyAsync(recipients.Where(id => id != viewer.Id), NotificationType.SupervisionDocumentDecided, title,
                $"{document.Project.Code} — {SupervisionDocumentSupport.Label(document)}: {message}", SupervisionKit.DocumentNotice, document.Id, now);
        }
    }
}
