namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>إحالة رئيس الفرع إلى مدير المشاريع: قرار الديوان المركزي كما في الكتاب (1 موافقة، 2 رفض — الملاحظة إلزامية)</summary>
    public class StudyDiwanReferFormDto
    {
        public int CentralDecision { get; set; }
        public string? Note { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
