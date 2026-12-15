namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>إعادة إدارة التصميم الجدول الزمني لتنفيذ المشروع إلى التخطيط — السبب إلزامي (يُحفظ في المشروع وسجل الدراسة)</summary>
    public class StudyScheduleReturnDto
    {
        public string Reason { get; set; } = string.Empty;
    }
}
