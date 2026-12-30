using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>إنذار غير ملغى على عقد (لاقتراح إنذار جديد)</summary>
    public sealed record SupervisionContractWarningRow(int DocumentId, string Number, SupervisionDocumentStatus Status, SupervisionWarningReason Reason, DateTime Deadline);
}
