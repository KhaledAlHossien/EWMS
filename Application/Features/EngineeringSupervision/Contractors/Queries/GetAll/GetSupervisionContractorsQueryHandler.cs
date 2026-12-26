using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Queries.GetAll
{
    public class GetSupervisionContractorsQueryHandler : IRequestHandler<GetSupervisionContractorsQuery, PagedResultDto<SupervisionContractorDto>>
    {
        private readonly ISupervisionContractorService _service;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractorsQueryHandler(ISupervisionContractorService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionContractorDto>> Handle(GetSupervisionContractorsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, page, pageSize);
            var today = DateTime.Today;
            foreach (var item in items) SupervisionContractorSupport.Complete(item, viewer, today);
            return new PagedResultDto<SupervisionContractorDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
