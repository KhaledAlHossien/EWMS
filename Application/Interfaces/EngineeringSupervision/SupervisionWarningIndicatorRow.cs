using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>إنذار مقاول معتمد</summary>
    public sealed record SupervisionWarningIndicatorRow(DateTime Date, SupervisionWarningReason Reason);
}
