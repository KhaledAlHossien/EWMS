namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>جهة فرعية مع جهتها الرئيسية</summary>
    public class StudySubBeneficiaryDto
    {
        public int Id { get; set; }
        public int MainBeneficiaryId { get; set; }
        public string MainBeneficiaryName { get; set; } = string.Empty;
        public string? MainBeneficiaryCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        /// <summary>مختارة في طلبات: لا تُحذف ولا تنتقل إلى جهة رئيسية أخرى (تُعطَّل)</summary>
        public bool InUse { get; set; }
    }
}
