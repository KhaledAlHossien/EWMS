using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Queries.Calculate
{
    /// <summary>معاينة حساب الغرامة أثناء تعبئة النموذج، بلا حفظ</summary>
    public record CalculateSupervisionPenaltyQuery(int ContractId, DateTime? DelayTo, int JustifiedDays, decimal? StatementsTotal) : IRequest<SupervisionPenaltyCalculationDto>;
}
