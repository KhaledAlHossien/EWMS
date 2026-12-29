using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionWaitingSignatureRow(int DocumentId, SupervisionApprovalKind Kind, SupervisionSignerRole? Role, int? UserId, string? UserName,
        string? Title, int Step, bool IsPending, DateTime? DecidedAt);
}
