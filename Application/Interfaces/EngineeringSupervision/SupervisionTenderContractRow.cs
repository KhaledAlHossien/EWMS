using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عقد أُنشئ من ترسية عملية تعاقد</summary>
    public sealed record SupervisionTenderContractRow(int Id, string? Number, SupervisionContractStatus Status);
}
