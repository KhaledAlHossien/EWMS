using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Update
{
    /// <summary>الاسم والتفعيل؛ المعطَّل لا يُختار لمشروع جديد ويبقى في مشاريعه</summary>
    public class UpdateSupervisionExecutingBranchCommandHandler : IRequestHandler<UpdateSupervisionExecutingBranchCommand, SupervisionExecutingBranchDto>
    {
        private readonly ISupervisionExecutingBranchService _service;
        private readonly SupervisionExecutingBranchSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionExecutingBranchCommandHandler(ISupervisionExecutingBranchService service, SupervisionExecutingBranchSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionExecutingBranchDto> Handle(UpdateSupervisionExecutingBranchCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            var name = request.Dto.Name.Trim();
            await _support.EnsureNameFreeAsync(entity.BranchId, name, entity.Id);

            var changes = new SupervisionChanges().Add("الاسم", entity.Name, name)
                .Add("الحالة", entity.IsActive ? "مفعّل" : "معطّل", request.Dto.IsActive ? "مفعّل" : "معطّل");
            entity.Name = name;
            entity.IsActive = request.Dto.IsActive;
            await _service.UpdateAsync(entity, request.Dto.RowVersion);
            if (changes.Any)
                await _kit.LogAsync(entity.BranchId, null, SupervisionEntityType.ExecutingBranch, entity.Id, SupervisionLogAction.Edited,
                    $"عدّل الفرع التنفيذي {name}", changes.Text);
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}
