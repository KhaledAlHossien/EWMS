namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>ما أخذه عقد من بند في جدول الكميات. الكود يربط النسخ: بند تعاقد عليه من V1 يبقى محسوباً على البند نفسه في V2</summary>
    public sealed record SupervisionContractedRow(int ContractId, int BoqId, int BoqItemId, string Code, decimal Quantity);
}
