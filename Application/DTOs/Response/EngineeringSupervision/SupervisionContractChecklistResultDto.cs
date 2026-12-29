namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>بطاقة التحقق قبل توقيع العقد</summary>
    public class SupervisionContractChecklistResultDto
    {
        public int ContractId { get; set; }
        public List<SupervisionChecklistAnswerDto> Items { get; set; } = [];
        /// <summary>بنود غير متوفرة أو لم تُفحص</summary>
        public int Missing { get; set; }
        /// <summary>إصدار العقد</summary>
        public byte[] RowVersion { get; set; } = [];
        public bool CanEdit { get; set; }
    }
}
