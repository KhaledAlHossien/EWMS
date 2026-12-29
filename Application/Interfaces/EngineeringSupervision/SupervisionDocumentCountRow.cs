using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <param name="IsCurrent">في الفترة المطلوبة، وإلا في السابقة</param>
    public sealed record SupervisionDocumentCountRow(SupervisionDocumentKind Kind, SupervisionDocumentSource Source, bool IsCurrent, int Count);
}
