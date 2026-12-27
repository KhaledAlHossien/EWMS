namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>تسجيل زيارة قبل الخروج إليها (أو بعده لزيارة تمت)؛ ونتائجها في نموذج منفصل بعد العودة</summary>
    public class SupervisionVisitFormDto
    {
        /// <summary>عقد موقّع؛ لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        /// <summary>1 دورية، 2 نهائية، 3 طارئة</summary>
        public int VisitType { get; set; }
        /// <summary>1 زيارة كادر الإشراف (من الإدارة)، 2 تقرير زيارة وارد من الفرع التنفيذي</summary>
        public int Source { get; set; }
        /// <summary>موعد الخروج بالتاريخ والوقت</summary>
        public DateTime PlannedAt { get; set; }
        public string? PaperNumber { get; set; }
        /// <summary>الغرض من الزيارة أو ملاحظات لمن يخرج</summary>
        public string? Summary { get; set; }
        /// <summary>من يخرج إلى الزيارة (واحد على الأقل)؛ null في التعديل = بلا تغيير</summary>
        public List<SupervisionPersonFormDto>? People { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
