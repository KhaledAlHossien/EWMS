using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionTenderStageRow(int Id, int BranchId, int ProjectId, string ProjectCode, string ProjectName, SupervisionProjectStatus ProjectStatus,
        string Number, string Title, SupervisionTenderPath Path, SupervisionTenderStatus Status, DateTime StatusSince, DateTime? ClosesAt, int OfferValidityDays,
        DateTime? ObjectionEndsOn, DateTime? AwardDeadline);
}
