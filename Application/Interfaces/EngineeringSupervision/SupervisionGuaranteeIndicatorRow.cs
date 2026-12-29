using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionGuaranteeIndicatorRow(SupervisionGuaranteeStatus Status, DateTime DecisionDate, SupervisionCurrency Currency, decimal Amount);
}
