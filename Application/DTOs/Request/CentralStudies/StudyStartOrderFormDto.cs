namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>أمر بدء الدراسة (PIO) — معرّف كتاب الموافقة المركزي المحال عند الإنشاء فقط</summary>
    public class StudyStartOrderFormDto
    {
        /// <summary>معاملة ديوان معتمدة بقرار موافقة مركزي</summary>
        public int DiwanTransactionId { get; set; }
        public int CompetentDepartmentId { get; set; }
        /// <summary>مدير المشروع: موظف (ProjectManagerUserId) أو اسم من خارج النظام (ExternalManagerName)، واحد بالضبط</summary>
        public int? ProjectManagerUserId { get; set; }
        public string? ExternalManagerName { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime StudyStartDate { get; set; }
        public DateTime StudyDeadline { get; set; }
        /// <summary>اسم المشروع (≤ 200، إلزامي عند الإرسال): يُنشأ المشروع به تلقائياً عند اعتماد الأمر، وتواريخه من مدة الدراسة</summary>
        public string? ProjectName { get; set; }
        /// <summary>الكوادر: عدد من كل اختصاص (اختصاص مرة واحدة). تُزامَن بالاختصاص في كل حفظ.</summary>
        public List<ResponseStaffFormDto> Staff { get; set; } = [];
        public List<StudyItemFormDto> Resources { get; set; } = [];
        public byte[]? RowVersion { get; set; }
    }
}
