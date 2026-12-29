namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionBidWithdrawDto
    {
        /// <summary>true انسحب، false تراجع عن تسجيل انسحابه</summary>
        public bool Withdraw { get; set; }
        /// <summary>إلزامي مع الانسحاب</summary>
        public string? Reason { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
