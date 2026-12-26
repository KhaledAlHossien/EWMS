namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>تسجيل توقيع العقد: رقمه الرسمي وتاريخه</summary>
    public class SupervisionContractSignFormDto
    {
        public string? Number { get; set; }
        public DateTime ContractDate { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
