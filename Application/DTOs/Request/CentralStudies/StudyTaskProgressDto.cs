namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>تحديث الإنجاز من المكلَّف: النسبة 0–100 والحالة (3 = منجزة تجعل النسبة 100)</summary>
    public class StudyTaskProgressDto
    {
        public decimal Progress { get; set; }
        public int Status { get; set; }
    }
}
