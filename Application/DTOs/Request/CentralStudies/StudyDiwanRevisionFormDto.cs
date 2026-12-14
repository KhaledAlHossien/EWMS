namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>اختيار مدير المشاريع بعد الرفض المركزي: 1 تعديل تخطيطي (يعدّله ويوقّعه بنفسه)، 2 تعديل فني (إلى القسم المتابع)</summary>
    public class StudyDiwanRevisionFormDto
    {
        public int Kind { get; set; }
        public string Reason { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
