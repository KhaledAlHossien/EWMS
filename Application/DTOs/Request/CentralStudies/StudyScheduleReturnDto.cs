namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>إعادة إدارة التصميم مخطط التنفيذ الزمني إلى التخطيط — السبب إلزامي (يُحفظ في المشروع وسجل الدراسة)</summary>
    public class StudyScheduleReturnDto
    {
        public string Reason { get; set; } = string.Empty;
    }
}
