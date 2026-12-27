using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.FollowUp;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Queries.GetAll
{
    public class GetSupervisionContractsQueryHandler : IRequestHandler<GetSupervisionContractsQuery, PagedResultDto<SupervisionContractDto>>
    {
        private readonly ISupervisionContractService _service;
        private readonly SupervisionFollowUpSupport _followUp;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractsQueryHandler(ISupervisionContractService service, SupervisionFollowUpSupport followUp, SupervisionKit kit)
        {
            _service = service;
            _followUp = followUp;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionContractDto>> Handle(GetSupervisionContractsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer), page, pageSize);
            foreach (var item in items) SupervisionContractSupport.Complete(item, viewer);
            await _followUp.AddAsync(items, viewer, DateTime.Now);
            return new PagedResultDto<SupervisionContractDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
