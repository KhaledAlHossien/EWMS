using Application.DTOs.Response;
using Application.Features.CentralStudies.Responses;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Approvals.Commands.Decide
{
    public class DecideStudyApprovalCommandHandler : IRequestHandler<DecideStudyApprovalCommand, StudyApprovalDto>
    {
        private readonly IStudyApprovalService _service;
        private readonly IUserSignatureService _signatures;
        private readonly IStudyResponseService _responses;
        private readonly StudyKit _kit;

        public DecideStudyApprovalCommandHandler(IStudyApprovalService service, IUserSignatureService signatures, IStudyResponseService responses, StudyKit kit)
        {
            _service = service;
            _signatures = signatures;
            _responses = responses;
            _kit = kit;
        }

        public async Task<StudyApprovalDto> Handle(DecideStudyApprovalCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var row = await _service.GetWithOwnerAsync(request.Id) ?? throw new KeyNotFoundException("سطر التوقيع غير موجود");
            var owner = ApprovalOwner.Of(row);
            StudyRules.EnsureInScope(viewer, owner.BranchId);
            // معاملة الديوان لا تُوقَّع هنا: رئيس الفرع يحدد قرار المركز من صفحتها (StudyDiwanTransactions/Refer أو Return)
            if (owner.Type == StudyEntityType.DiwanTransaction)
                throw new InvalidOperationException("معاملة الديوان يقرّر فيها رئيس الفرع من صفحتها: إحالة إلى مدير المشاريع بموافقة أو برفض، أو إعادة إلى الديوان");

            var siblings = await _service.GetForOwnerAsync(owner.Type, owner.Id);
            var current = siblings.First(s => s.Id == row.Id);
            if (!StudyKit.CanDecide(viewer, current, siblings, owner))
                throw new UnauthorizedAccessException(Explain(viewer, row, siblings, owner));

            var decision = (StudyDecision)request.Dto.Decision;
            // إشعار الرد: لا يعتمد طرف قبل أن يكتب جزءه (الرفض متاح دائماً)
            if (owner.Type == StudyEntityType.Response && StudyRules.IsPositive(decision))
            {
                var response = await _responses.GetByIdAsync(owner.Id) ?? throw new KeyNotFoundException("إشعار الرد غير موجود");
                if (StudyResponseParts.BlockedApproval(response, row.SignerRole) is { } blocked)
                    throw new InvalidOperationException(blocked);
            }
            var now = DateTime.Now;
            row.Decision = decision;
            row.SignerUserId = viewer.Id;
            row.JobTitle = viewer.User.Role?.Name;
            row.SignatureId = await _signatures.GetCurrentIdAsync(viewer.Id);
            row.DecidedAt = now;
            row.Note = string.IsNullOrWhiteSpace(request.Dto.Note) ? null : request.Dto.Note.Trim();

            // حالة المستند بعد القرار
            var decisions = siblings.Select(s => s.Id == row.Id ? decision : s.Decision).ToList();
            bool? final = decision == StudyDecision.Rejected ? false
                : decisions.All(StudyRules.IsPositive) ? true
                : null;
            if (final is bool approved) ApplyFinal(row, approved, decisions, now);

            await _service.SaveAsync();

            var verb = decision == StudyDecision.Rejected ? StudyLogAction.Rejected : StudyLogAction.Approved;
            await _kit.LogAsync(owner.RequestId, owner.Type, owner.Id, verb,
                $"{StudyRules.Name(decision)} بصفة {StudyRules.Name(row.SignerRole)} على {StudyRules.Name(owner.Type)} {owner.Number}", row.Note);
            // رد معدّل بعد رفض مركزي: اعتماده يعيد المعاملة إلى الديوان لصادر جديد (NotifyNextStepAsync أدناه يُشعر موظفيه)
            if (final == true && row.Response?.DiwanTransaction is { Stage: StudyDiwanStage.ReadyToResend } ready)
                await _kit.LogAsync(owner.RequestId, StudyEntityType.DiwanTransaction, ready.Id, StudyLogAction.Edited,
                    $"اعتُمد إشعار الرد المعدّل — معاملة الديوان {ready.TransactionNumber} جاهزة لصادر جديد");

            if (final is bool done)
            {
                if (done)
                {
                    await _kit.LogAsync(owner.RequestId, owner.Type, owner.Id, StudyLogAction.Approved,
                        $"اعتُمد {StudyRules.Name(owner.Type)} {owner.Number} نهائياً");
                    await _kit.NotifyNextStepAsync(owner.Type, owner.Id);   // لمن يصدر المستند التالي
                }
                await _kit.NotifyDecisionAsync(owner, done, row.Note);
            }
            else
            {
                await _kit.NotifyNextSignersAsync(owner with { Pending = true });
            }

            var updated = (await _service.GetForOwnerAsync(owner.Type, owner.Id)).First(s => s.Id == row.Id);
            var dto = _kit.Mapper.Map<StudyApprovalDto>(updated);
            return dto;
        }

        /// <summary>القرار النهائي ينتقل إلى المستند (وللـ CDA إلى النسخة والمخطط، وللمشروع يكتمل)</summary>
        private static void ApplyFinal(StudyApproval row, bool approved, List<StudyDecision> decisions, DateTime now)
        {
            var status = approved ? StudyDocumentStatus.Approved : StudyDocumentStatus.Rejected;
            if (row.Assignment != null) { row.Assignment.Status = status; row.Assignment.UpdatedAt = now; }
            else if (row.Response != null)
            {
                row.Response.Status = status;
                row.Response.UpdatedAt = now;
                // الرد قيد التعديل بعد رفض مركزي: اعتماده = المعاملة جاهزة لصادر جديد؛ رفضه = يعود إلى القسم المتابع (تعديل فني)
                if (row.Response.DiwanTransaction is { } revised && StudyRules.InDiwanRevision(revised.Stage))
                {
                    revised.Stage = approved ? StudyDiwanStage.ReadyToResend : StudyDiwanStage.TechnicalRevision;
                    revised.Status = StudyRules.StatusOf(revised.Stage);
                    revised.UpdatedAt = now;
                }
            }
            else if (row.StartOrder != null) { row.StartOrder.Status = status; row.StartOrder.UpdatedAt = now; }
            else if (row.DesignApproval is { } cda)
            {
                cda.Decision = !approved ? StudyDecision.Rejected
                    : decisions.Contains(StudyDecision.ApprovedWithNotes) ? StudyDecision.ApprovedWithNotes
                    : StudyDecision.Approved;
                cda.UpdatedAt = now;
                cda.Version.Status = approved ? DrawingStatus.Approved : DrawingStatus.Rejected;
                // مخطط له نسخة معتمدة سابقاً يبقى معتمداً إن رُفضت نسخة لاحقة
                if (approved || cda.Version.Drawing.Status != DrawingStatus.Approved)
                    cda.Version.Drawing.Status = cda.Version.Status;
                cda.Version.Drawing.UpdatedAt = now;
            }
            else if (row.Project is { } project && approved)
            {
                project.Status = StudyProjectStatus.Completed;
                project.ActualEndDate ??= now.Date;
                project.UpdatedAt = now;
            }
            else if (row.Project is { } rejected)
            {
                // رفض الإنجاز يعيد المشروع إلى الأقسام: يُصحَّح العمل ثم يمرّ بضبط الجودة من جديد (خطوة إلزامية)
                rejected.QualityPhase = StudyQualityPhase.Execution;
                rejected.UpdatedAt = now;
            }
        }

        /// <summary>سبب واضح لرفض التوقيع</summary>
        private static string Explain(Common.Viewer viewer, StudyApproval row, List<StudyApproval> siblings, ApprovalOwner owner)
        {
            if (!owner.Pending) return "المستند ليس بانتظار الاعتماد";
            if (row.Decision != StudyDecision.Pending) return "صدر القرار على هذا السطر مسبقاً";
            if (!viewer.Has(StudyRules.SignPermission(row.SignerRole))) return $"لا تملك صلاحية التوقيع بصفة {StudyRules.Name(row.SignerRole)}";
            if (StudyRules.IsDepartmentRole(row.SignerRole) && !StudyRules.InDepartment(viewer, owner.RoleDepartmentId))
                return $"يوقّع بصفة {StudyRules.Name(row.SignerRole)} موظفو القسم المعني بالمستند فقط";
            if (siblings.Any(s => s.SortOrder < row.SortOrder && !StudyRules.IsPositive(s.Decision))) return "لم يوقّع من قبلك في الترتيب بعد";
            return "وقّعت على هذا المستند بصفة أخرى — لا يوقّع الشخص مرتين على المستند نفسه";
        }
    }
}
