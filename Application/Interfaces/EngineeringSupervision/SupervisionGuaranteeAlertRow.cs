namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>كفالة محجوزة لها تاريخ انتهاء وما أُرسل من تنبيهيها — للتنبيه الدوري</summary>
    public sealed record SupervisionGuaranteeAlertRow(int Id, int ProjectId, int BranchId, string ProjectCode, string ProjectName, int? FollowerUserId,
        string Label, DateTime ExpiryDate, DateTime? FirstAlertAt, DateTime? SecondAlertAt);
}
