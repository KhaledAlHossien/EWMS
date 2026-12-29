using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <param name="PreviousPath">مسار العملية التي أُعيد طرحها بهذه</param>
    public sealed record SupervisionTenderIndicatorRow(SupervisionTenderPath Path, SupervisionTenderStatus Status, DateTime StatusSince, SupervisionTenderClosingCause? Cause,
        DateTime CreatedAt, DateTime? OpensAt, SupervisionTenderPath? PreviousPath);
}
