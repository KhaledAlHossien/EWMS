using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>وثيقة تقوم على وثيقة أخرى (محضر استلام على قرار لجنته، مطابقة كشوف على تقرير كمياتها…)</summary>
    public sealed record SupervisionDependantRow(SupervisionDocumentKind Kind, string Number);
}
