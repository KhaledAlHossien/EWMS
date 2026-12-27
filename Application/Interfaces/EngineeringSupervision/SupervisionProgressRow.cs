using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>وثيقة من خطوات استلام العقد</summary>
    /// <param name="Effective">سرى أثرها على العقد (محضر استلام «مرفوض» يُؤرشف بلا أثر)</param>
    public sealed record SupervisionProgressRow(int DocumentId, SupervisionDocumentKind Kind, string Number, SupervisionDocumentStatus Status, DateTime DocumentDate,
        bool Effective, int Signatures, int Signed);
}
