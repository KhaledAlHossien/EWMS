namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>المشروع — StartOrderId و Code عند الإنشاء فقط (الكود يُنسخ من التكليف، ويُطلب هنا إن خلا التكليف منه)</summary>
    public class StudyProjectFormDto
    {
        public int StartOrderId { get; set; }
        public string? Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime PlannedStartDate { get; set; }
        public DateTime PlannedEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        /// <summary>
        /// عند التعديل فقط (عند الإنشاء يُنسخ المدير من أمر البدء): موظف (ManagerUserId) أو اسم من خارج النظام (ExternalManagerName).
        /// الاثنان فارغان = بلا تغيير، والاثنان معاً = 400.
        /// </summary>
        public int? ManagerUserId { get; set; }
        public string? ExternalManagerName { get; set; }
        /// <summary>عند التعديل فقط: 1 جارٍ أو 2 معلّق (الإكمال بالاعتماد والإلغاء بـ Cancel)</summary>
        public int? Status { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
