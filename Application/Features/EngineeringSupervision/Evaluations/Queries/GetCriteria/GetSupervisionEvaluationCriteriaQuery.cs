using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Queries.GetCriteria
{
    /// <summary>محاور بطاقة التقييم وبنودها، لبطاقة جديدة</summary>
    public record GetSupervisionEvaluationCriteriaQuery : IRequest<List<SupervisionEvaluationAxisDto>>;
}
