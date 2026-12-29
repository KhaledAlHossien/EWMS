using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionBidIndicatorRow(DateTime ReceivedAt, SupervisionBidStatus Status, bool HasDocsScore, bool HasTechnicalScore);
}
