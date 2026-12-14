namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>إعادة رئيس الفرع المعاملة إلى الديوان لتصحيحها أو تصحيح مرفقاتها (السبب إلزامي)</summary>
    public class StudyDiwanReturnFormDto
    {
        public string Reason { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
