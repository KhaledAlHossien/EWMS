using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>وثيقة أخرى من النوع نفسه على العقد (كتاب الغرامة واحد لكل عقد، ومحضر استلام واحد قيد الإعداد)</summary>
    public sealed record SupervisionOtherDocumentRow(string Number, SupervisionDocumentStatus Status);
}
