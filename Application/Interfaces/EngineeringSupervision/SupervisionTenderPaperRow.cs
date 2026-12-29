using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <param name="MovedAt">آخر حركة عليها: تعديل أو رفض أو أرشفة</param>
    public sealed record SupervisionTenderPaperRow(int TenderId, int DocumentId, SupervisionDocumentKind Kind, SupervisionTenderPhase? Phase, string Number,
        SupervisionDocumentStatus Status, int CreatedByUserId, string CreatedByName, DateTime? SubmittedAt, DateTime MovedAt);
}
