using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Queries.GetAll
{
    public class GetSupervisionContractChangesQueryHandler : IRequestHandler<GetSupervisionContractChangesQuery, PagedResultDto<SupervisionContractChangeDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionChangeSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractChangesQueryHandler(ISupervisionDocumentService service, SupervisionChangeSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionContractChangeDto>> Handle(GetSupervisionContractChangesQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer),
                [SupervisionDocumentKind.ChangeOrder], viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionContractChangeDto> { Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
