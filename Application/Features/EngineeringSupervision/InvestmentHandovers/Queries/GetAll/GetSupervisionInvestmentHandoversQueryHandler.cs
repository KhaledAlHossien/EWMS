using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Queries.GetAll
{
    public class GetSupervisionInvestmentHandoversQueryHandler
        : IRequestHandler<GetSupervisionInvestmentHandoversQuery, PagedResultDto<SupervisionInvestmentHandoverDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionInvestmentHandoverSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionInvestmentHandoversQueryHandler(ISupervisionDocumentService service, SupervisionInvestmentHandoverSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionInvestmentHandoverDto>> Handle(GetSupervisionInvestmentHandoversQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer),
                [SupervisionDocumentKind.InvestmentHandover], viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionInvestmentHandoverDto>
            {
                Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize
            };
        }
    }
}
