using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Queries.GetAll
{
    public class GetSupervisionComplaintsQueryHandler : IRequestHandler<GetSupervisionComplaintsQuery, PagedResultDto<SupervisionComplaintDto>>
    {
        private readonly ISupervisionComplaintService _service;
        private readonly SupervisionKit _kit;

        public GetSupervisionComplaintsQueryHandler(ISupervisionComplaintService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionComplaintDto>> Handle(GetSupervisionComplaintsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (items, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer), page, pageSize);
            items.ForEach(i => SupervisionComplaintSupport.Complete(i, viewer));
            return new PagedResultDto<SupervisionComplaintDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
