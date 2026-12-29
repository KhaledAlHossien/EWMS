using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عملية تعاقد اقترب موعدها أو فات، ولم يُرسل تنبيهها بعد</summary>
    public sealed record SupervisionTenderAlertRow(int TenderId, string Number, string Title, SupervisionTenderPath Path, SupervisionTenderStatus Status, int BranchId,
        int? FollowerUserId, string ProjectCode, string ProjectName, DateTime ClosesAt, DateTime? AwardDeadline, DateTime? CommitteeAlertAt);
}
