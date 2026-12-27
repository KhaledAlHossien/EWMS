using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Queries.GetAll
{
    public class GetSupervisionEvaluationsQueryHandler : IRequestHandler<GetSupervisionEvaluationsQuery, PagedResultDto<SupervisionEvaluationDto>>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionEvaluationSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionEvaluationsQueryHandler(ISupervisionDocumentService service, SupervisionEvaluationSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<PagedResultDto<SupervisionEvaluationDto>> Handle(GetSupervisionEvaluationsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (page, pageSize) = SupervisionRules.NormalizePaging(request.Filter.Page, request.Filter.PageSize);
            var (headers, total) = await _service.SearchAsync(request.Filter, SupervisionRules.BranchLimit(viewer),
                [SupervisionDocumentKind.ContractorEvaluation], viewer.Id, page, pageSize);
            return new PagedResultDto<SupervisionEvaluationDto> { Items = await _support.ListAsync(headers, viewer), TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
