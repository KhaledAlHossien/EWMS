namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>إعادة المشروع من ضبط الجودة إلى الأقسام — السبب إلزامي (يُحفظ في المشروع وسجل الدراسة)</summary>
    public class StudyQualityReturnDto
    {
        public string Reason { get; set; } = string.Empty;
    }
}
