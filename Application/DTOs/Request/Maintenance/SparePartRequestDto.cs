namespace Application.DTOs.Request.Maintenance
{
    // ==================== مخزون قطع الغيار ====================

    /// <summary>بيانات القطعة (الإضافة والتعديل). الكمية والسعر لا يُرسلان هنا — يتغيّران بالإدخال والصرف والتسوية فقط.</summary>
    public class SparePartRequestDto
    {
        /// <summary>قسم المخزون — يُقبل عند الإنشاء لمن يدير أكثر من قسم (مدير النظام)، وإلا فقسم المستخدم</summary>
        public int? DepartmentId { get; set; }

        public string Name { get; set; } = string.Empty;
        public string PartNumber { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal MinQuantity { get; set; }

        public List<int> DeviceTypeIds { get; set; } = [];
        public List<int> DeviceCompanyIds { get; set; } = [];
    }
}
