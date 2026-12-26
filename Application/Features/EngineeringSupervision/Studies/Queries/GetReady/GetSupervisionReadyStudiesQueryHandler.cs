using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetReady
{
    public class GetSupervisionReadyStudiesQueryHandler : IRequestHandler<GetSupervisionReadyStudiesQuery, PagedResultDto<SupervisionReadyStudyDto>>
    {
        private readonly ISupervisionStudyService _service;

        public GetSupervisionReadyStudiesQueryHandler(ISupervisionStudyService service) => _service = service;

        public async Task<PagedResultDto<SupervisionReadyStudyDto>> Handle(GetSupervisionReadyStudiesQuery request, CancellationToken ct)
        {
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchReadyAsync(request.Filter, page, pageSize);
            return new PagedResultDto<SupervisionReadyStudyDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
