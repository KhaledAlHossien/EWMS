using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Organization;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Create
{
    public class CreateSupervisionExecutingBranchCommandHandler : IRequestHandler<CreateSupervisionExecutingBranchCommand, SupervisionExecutingBranchDto>
    {
        private readonly ISupervisionExecutingBranchService _service;
        private readonly SupervisionExecutingBranchSupport _support;
        private readonly IBranchService _branches;
        private readonly SupervisionKit _kit;

        public CreateSupervisionExecutingBranchCommandHandler(ISupervisionExecutingBranchService service, SupervisionExecutingBranchSupport support,
            IBranchService branches, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _branches = branches;
            _kit = kit;
        }

        public async Task<SupervisionExecutingBranchDto> Handle(CreateSupervisionExecutingBranchCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var branchId = SupervisionRules.BranchForNew(viewer, request.Dto.BranchId);
            if (!await _branches.ExistsAsync(branchId)) throw new KeyNotFoundException("الفرع غير موجود");
            var name = request.Dto.Name.Trim();
            await _support.EnsureNameFreeAsync(branchId, name);

            var entity = new SupervisionExecutingBranch { BranchId = branchId, Name = name, IsActive = request.Dto.IsActive };
            await _service.AddAsync(entity);
            await _kit.LogAsync(branchId, null, SupervisionEntityType.ExecutingBranch, entity.Id, SupervisionLogAction.Created, $"أضاف الفرع التنفيذي {name}");
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}
