namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>نسخة جديدة من جدول الكميات بالإدخال (الاستيراد من Excel في Import)</summary>
    public class SupervisionBoqFormDto
    {
        /// <summary>عملة الأسعار التقديرية: 1 دولار، 2 ليرة سورية</summary>
        public int Currency { get; set; }
        public List<SupervisionBoqItemFormDto> Items { get; set; } = [];
    }
}
