namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>الموقوف والمحروم لا يُتعاقد معهما حتى تنتهي مدة القرار (StatusUntil) أو يُعاد تفعيلهما</summary>
    public enum SupervisionContractorStatus
    {
        Active = 1,      // نشط
        Suspended = 2,   // موقوف
        Banned = 3       // محروم من التعاقد
    }
}
