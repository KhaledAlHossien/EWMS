namespace Application.DTOs.Request.Maintenance
{
    public class SparePartFilterDto
    {
        /// <summary>يحتوي في الاسم، أو يبدأ برقم القطعة</summary>
        public string? Search { get; set; }
        public int? DepartmentId { get; set; }
        public int? DeviceTypeId { get; set; }
        /// <summary>القطع التي نزلت تحت حدها الأدنى فقط</summary>
        public bool LowStock { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 25;
    }
}
