using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Queries.GetCriteria
{
    public class GetSupervisionEvaluationCriteriaQueryHandler : IRequestHandler<GetSupervisionEvaluationCriteriaQuery, List<SupervisionEvaluationAxisDto>>
    {
        private readonly ISupervisionEvaluationService _service;

        public GetSupervisionEvaluationCriteriaQueryHandler(ISupervisionEvaluationService service) => _service = service;

        public async Task<List<SupervisionEvaluationAxisDto>> Handle(GetSupervisionEvaluationCriteriaQuery request, CancellationToken ct) =>
            SupervisionEvaluationRules.Axes(await _service.GetCriteriaAsync());
    }
}
