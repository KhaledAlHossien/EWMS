using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.ExecutingBranches
{
    /// <summary>ما تتشاركه عمليات قائمة الأفرع التنفيذية: التحميل بالحدّ، وتفرّد الاسم، والأعلام</summary>
    public class SupervisionExecutingBranchSupport
    {
        private readonly ISupervisionExecutingBranchService _service;

        public SupervisionExecutingBranchSupport(ISupervisionExecutingBranchService service) => _service = service;

        public async Task<SupervisionExecutingBranch> LoadAsync(int id, Viewer viewer)
        {
            var entity = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("الفرع التنفيذي غير موجود");
            SupervisionRules.EnsureInScope(viewer, entity.BranchId);
            return entity;
        }

        public async Task EnsureNameFreeAsync(int branchId, string name, int? excludeId = null)
        {
            if (await _service.NameExistsAsync(branchId, name, excludeId))
                throw new InvalidOperationException($"«{name}» موجود في قائمة الأفرع التنفيذية");
        }

        public static SupervisionExecutingBranchDto Complete(SupervisionExecutingBranchDto dto, Viewer viewer)
        {
            dto.CanEdit = SupervisionRules.Can(viewer, SupervisionPermissions.EditExecutingBranch, dto.BranchId);
            dto.CanDelete = dto.ProjectsCount == 0 && SupervisionRules.Can(viewer, SupervisionPermissions.DeleteExecutingBranch, dto.BranchId);
            return dto;
        }

        public async Task<SupervisionExecutingBranchDto> DetailAsync(int id, Viewer viewer) =>
            Complete(await _service.GetDtoAsync(id) ?? throw new KeyNotFoundException("الفرع التنفيذي غير موجود"), viewer);
    }
}
