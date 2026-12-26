using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Queries.GetAll
{
    public class GetSupervisionGuaranteesQueryHandler : IRequestHandler<GetSupervisionGuaranteesQuery, PagedResultDto<SupervisionGuaranteeDto>>
    {
        private readonly ISupervisionGuaranteeService _service;
        private readonly SupervisionGuaranteeSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionGuaranteesQueryHandler(ISupervisionGuaranteeService service, SupervisionGuaranteeSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionGuaranteeDto>> Handle(GetSupervisionGuaranteesQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer), DateTime.Today, page, pageSize);
            foreach (var item in items) await _support.CompleteAsync(item, viewer);
            return new PagedResultDto<SupervisionGuaranteeDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
