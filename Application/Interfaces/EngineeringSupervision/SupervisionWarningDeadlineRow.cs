using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>إنذار معتمد على عقد قائم، بمهلته (تنبيه انتهائها ومواعيد لوحة التعاقد)</summary>
    public sealed record SupervisionWarningDeadlineRow(int DocumentId, string Number, SupervisionWarningReason Reason, string RequiredAction, DateTime Deadline,
        int ContractId, string? ContractNumber, string ContractTitle, string ContractorName, int BranchId, int? FollowerUserId, int ProjectId, string ProjectCode, string ProjectName);
}
