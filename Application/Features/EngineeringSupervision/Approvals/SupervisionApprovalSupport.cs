using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision.Approvals
{
    /// <summary>
    /// ما تتشاركه عمليات التوقيع الإلكتروني: من يوقّع عند الإرسال، وعرض التواقيع بأعلامها ومن ينتظره كل منها، وإشعار الخطوة التي
    /// جاء دورها. الترتيب والصلاحيات في SupervisionSigningRules.
    /// </summary>
    public class SupervisionApprovalSupport
    {
        private readonly ISupervisionApprovalService _service;
        private readonly SupervisionKit _kit;

        public SupervisionApprovalSupport(ISupervisionApprovalService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        // ════════════════════ الإرسال ════════════════════

        /// <summary>أعضاء اللجنة الذين يوقّعون في النظام: حساب نشط في الفرع وصلاحية توقيع محاضر اللجان؛ وغيرهم يوقّع على الورق</summary>
        public async Task<HashSet<int>> SigningMembersAsync(IEnumerable<int?> userIds, int branchId) =>
            (await _kit.HoldersAmongAsync(userIds.Where(id => id is > 0).Select(id => id!.Value).Distinct().ToList(), branchId, SupervisionPermissions.SignAsMember))
            .ToHashSet();

        /// <summary>سطور التوقيع من أولها (تُستبدل بها سطور إرسال سابق)، وتُحفظ مع الوثيقة</summary>
        public async Task StartAsync(SupervisionDocument document)
        {
            document.Approvals.RemoveAll(SupervisionSigningRules.IsSignature);
            var members = (document.Acceptance?.CommitteeDocument.Members ?? document.Members).OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToList();
            var signing = await SigningMembersAsync(members.Select(m => m.UserId), document.Project.BranchId);
            document.Approvals.AddRange(SupervisionSigningRules.RowsFor(document.Kind, members.Where(m => m.UserId is int id && signing.Contains(id)).ToList()));
        }

        /// <summary>يُشعر موقّعي الخطوة التي جاء دورها، عدا من أوصلها إليهم. منصب لا يحمل أحد صلاحيته يظهر فارغاً في تفاصيل الوثيقة</summary>
        public async Task NotifyStepAsync(SupervisionDocument document, Viewer viewer, DateTime now)
        {
            var rows = document.Approvals.Where(SupervisionSigningRules.IsSignature).ToList();
            var step = SupervisionSigningRules.CurrentStep(rows);
            HashSet<int> recipients = [];
            foreach (var row in rows.Where(r => r.SortOrder == step && r.Decision == SupervisionApprovalDecision.Pending))
            {
                if (row.Kind == SupervisionApprovalKind.Membership) recipients.Add(row.UserId!.Value);
                else recipients.UnionWith((await _kit.HoldersAsync(document.Project.BranchId, SupervisionSigningRules.PermissionOf(row.Role!.Value))).Select(u => u.Id));
            }
            recipients.Remove(viewer.Id);
            await _kit.NotifyAsync(recipients, NotificationType.SupervisionApprovalRequested, "وثيقة إشراف بانتظار توقيعك",
                $"{document.Project.Code} — {document.Project.Name}: {SupervisionDocumentSupport.Label(document)}", SupervisionKit.DocumentNotice, document.Id, now);
        }

        // ════════════════════ الـ DTO ════════════════════

        /// <summary>التواقيع بترتيبها، ومن يوقّع كل ما جاء دوره، وما أستطيع توقيعه منها</summary>
        public async Task<List<SupervisionSignatureDto>> SignaturesAsync(SupervisionDocumentDto document, Viewer viewer)
        {
            var kind = (SupervisionDocumentKind)document.Kind;
            var rows = await _service.GetForDocumentAsync(document.Id);
            var pending = document.Status == (int)SupervisionDocumentStatus.PendingSignatures;
            var step = pending ? rows.Where(IsPending).Min(r => (int?)r.Step) : null;
            var open = SupervisionRules.IsOpen((SupervisionProjectStatus)document.ProjectStatus) && SupervisionRules.InScope(viewer, document.BranchId);
            foreach (var row in rows)
            {
                var (rowKind, role) = ((SupervisionApprovalKind)row.Kind, (SupervisionSignerRole?)row.Role);
                row.Order = SupervisionSigningRules.DisplayOrder(kind, role, row.JobTitle);
                row.Capacity = SupervisionSigningRules.Capacity(rowKind, role, row.JobTitle);
                if (rowKind == SupervisionApprovalKind.Membership) row.JobTitle = null;
                row.IsClearance = SupervisionSigningRules.IsClearance(kind, role);
                row.DecisionName = SupervisionRules.Name((SupervisionApprovalDecision)row.Decision);
                if (row.Step != step || !IsPending(row)) continue;
                row.CanDecide = open && SupervisionSigningRules.IsSignerOf(rowKind, role, row.UserId, viewer);
                if (role is { } position)
                    row.Holders = (await _kit.HoldersAsync(document.BranchId, SupervisionSigningRules.PermissionOf(position))).Select(u => u.FullName).Order().ToList();
            }
            return rows.OrderBy(r => r.Step).ThenBy(r => r.Order).ThenBy(r => r.Id).ToList();
        }

        private static bool IsPending(SupervisionSignatureDto row) => row.Decision == (int)SupervisionApprovalDecision.Pending;
    }
}
