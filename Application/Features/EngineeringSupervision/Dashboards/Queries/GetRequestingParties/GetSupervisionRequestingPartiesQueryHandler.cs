using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Dashboards.Queries.GetRequestingParties
{
    /// <summary>الجهات الطالبة المكتوبة في عمليات التعاقد، خيارات فلتر المؤشرات</summary>
    public class GetSupervisionRequestingPartiesQueryHandler : IRequestHandler<GetSupervisionRequestingPartiesQuery, List<string>>
    {
        private readonly ISupervisionDashboardService _service;
        private readonly SupervisionKit _kit;

        public GetSupervisionRequestingPartiesQueryHandler(ISupervisionDashboardService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<List<string>> Handle(GetSupervisionRequestingPartiesQuery request, CancellationToken ct) =>
            await _service.GetRequestingPartiesAsync(SupervisionDashboardSupport.Limit(await _kit.ViewerAsync(), request.BranchId));
    }
}
