namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionItemsImportRowDto
    {
        /// <summary>رقم السطر في الملف</summary>
        public int Row { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool Ok { get; set; }
        /// <summary>الأخطاء، أو تنبيهات سطر صالح</summary>
        public string Message { get; set; } = string.Empty;
    }
}
