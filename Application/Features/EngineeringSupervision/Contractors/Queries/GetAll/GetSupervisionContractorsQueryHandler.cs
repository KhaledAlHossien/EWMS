using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Queries.GetAll
{
    public class GetSupervisionContractorsQueryHandler : IRequestHandler<GetSupervisionContractorsQuery, PagedResultDto<SupervisionContractorDto>>
    {
        private readonly ISupervisionContractorService _service;
        private readonly SupervisionContractorSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractorsQueryHandler(ISupervisionContractorService service, SupervisionContractorSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionContractorDto>> Handle(GetSupervisionContractorsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, page, pageSize);
            return new PagedResultDto<SupervisionContractorDto> { Items = await _support.CompleteAsync(items, viewer), TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
