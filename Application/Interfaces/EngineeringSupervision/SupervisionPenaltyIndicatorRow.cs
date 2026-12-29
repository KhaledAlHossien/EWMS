using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionPenaltyIndicatorRow(DateTime Date, SupervisionCurrency Currency, decimal Amount);
}
