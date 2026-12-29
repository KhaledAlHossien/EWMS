using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionCommitteeValidityRow(int DocumentId, int BranchId, SupervisionDocumentKind Kind, string Number, DateTime ValidUntil);
}
