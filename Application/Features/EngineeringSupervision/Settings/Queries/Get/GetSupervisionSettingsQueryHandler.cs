using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Settings.Queries.Get
{
    public class GetSupervisionSettingsQueryHandler : IRequestHandler<GetSupervisionSettingsQuery, SupervisionSettingsDto>
    {
        private readonly ISupervisionSettingsService _service;
        private readonly SupervisionSettingsSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionSettingsQueryHandler(ISupervisionSettingsService service, SupervisionSettingsSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionSettingsDto> Handle(GetSupervisionSettingsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var branchId = SupervisionSettingsSupport.ResolveBranch(viewer, request.BranchId);
            var saved = await _service.GetAsync(branchId);
            return await _support.ToDtoAsync(saved ?? SupervisionRules.DefaultSettings(branchId), saved != null, viewer);
        }
    }
}
