using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Complaints
{
    /// <summary>ما تتشاركه عمليات التظلمات: التحميل بالحدّ، والسجل، والـ DTO بأعلامه</summary>
    public class SupervisionComplaintSupport
    {
        private readonly ISupervisionComplaintService _service;
        private readonly SupervisionKit _kit;

        public SupervisionComplaintSupport(ISupervisionComplaintService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<SupervisionComplaint> LoadOpenAsync(int id, Viewer viewer)
        {
            var complaint = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("التظلم غير موجود");
            SupervisionRules.EnsureInScope(viewer, complaint.Tender.Project.BranchId);
            SupervisionRules.EnsureOpen(complaint.Tender.Project);
            return complaint;
        }

        /// <summary>تظلم لم يُبتّ فيه: يُعدَّل ويُحذف</summary>
        public async Task<SupervisionComplaint> LoadPendingAsync(int id, Viewer viewer)
        {
            var complaint = await LoadOpenAsync(id, viewer);
            if (complaint.Decision != SupervisionComplaintDecision.Pending)
                throw new InvalidOperationException($"التظلم {SupervisionRules.Name(complaint.Decision)} — يُتراجع عن القرار أولاً");
            return complaint;
        }

        public Task LogAsync(SupervisionComplaint complaint, SupervisionLogAction action, string verb, string? details = null) =>
            _kit.LogAsync(complaint.Tender.Project, SupervisionEntityType.Complaint, complaint.Id, action,
                $"{verb} تظلم {complaint.Contractor.Name} في {complaint.Tender.Number}", details);

        public async Task<SupervisionComplaintDto> DetailAsync(int id, Viewer viewer) =>
            Complete(await _service.GetDtoAsync(id) ?? throw new KeyNotFoundException("التظلم غير موجود"), viewer);

        public static SupervisionComplaintDto Complete(SupervisionComplaintDto dto, Viewer viewer)
        {
            dto.DecisionName = SupervisionRules.Name((SupervisionComplaintDecision)dto.Decision);
            var open = SupervisionRules.IsOpen((SupervisionProjectStatus)dto.ProjectStatus);
            bool Can(string permission) => open && SupervisionRules.Can(viewer, permission, dto.BranchId);
            dto.CanEdit = dto.CanDelete = dto.Decision == (int)SupervisionComplaintDecision.Pending && Can(SupervisionPermissions.RecordComplaint);
            dto.CanDecide = Can(SupervisionPermissions.DecideComplaint);
            return dto;
        }
    }
}
