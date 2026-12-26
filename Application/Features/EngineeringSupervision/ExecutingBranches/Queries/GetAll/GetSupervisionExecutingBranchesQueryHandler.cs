using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Queries.GetAll
{
    public class GetSupervisionExecutingBranchesQueryHandler : IRequestHandler<GetSupervisionExecutingBranchesQuery, List<SupervisionExecutingBranchDto>>
    {
        private readonly ISupervisionExecutingBranchService _service;
        private readonly SupervisionKit _kit;

        public GetSupervisionExecutingBranchesQueryHandler(ISupervisionExecutingBranchService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<List<SupervisionExecutingBranchDto>> Handle(GetSupervisionExecutingBranchesQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            if (request.BranchId is int chosen) SupervisionRules.EnsureInScope(viewer, chosen);
            var rows = await _service.GetAllAsync(request.BranchId ?? SupervisionRules.BranchLimit(viewer), request.ActiveOnly);
            return rows.Select(r => SupervisionExecutingBranchSupport.Complete(r, viewer)).ToList();
        }
    }
}
