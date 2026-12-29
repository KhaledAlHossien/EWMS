using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionComplaintIndicatorRow(DateTime FiledAt, SupervisionComplaintDecision Decision, DateTime? DecidedAt);
}
