namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عقد الملاحظة وفرع مشروعها (للحدّ ولربط الصور بها)</summary>
    public sealed record SupervisionFindingOwner(int ContractId, int BranchId);
}
