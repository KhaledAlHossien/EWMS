using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionHeldTotalRow(SupervisionGuaranteeKind Kind, SupervisionCurrency Currency, int Count, decimal Amount, int Expiring);
}
