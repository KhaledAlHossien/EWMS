using Domain.Entities.Organization;

namespace Domain.Entities.Maintenance
{
    /// <summary>
    /// قطعة غيار في مخزون قسم صيانة (قرار المستخدم 2026-10-05: مخزون لكل قسم). الكمية ومتوسط السعر لا يُعدَّلان مباشرة —
    /// يتغيّران فقط بحركات المخزون (SparePartMovement) داخل معاملة واحدة.
    /// </summary>
    public class SparePart
    {
        public int Id { get; set; }

        // القسم صاحب المخزون — يرى قطعه ويصرف منها موظفوه
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;

        public string Name { get; set; } = string.Empty;
        public string PartNumber { get; set; } = string.Empty;   // رقم القطعة (اختياري)
        public string Unit { get; set; } = string.Empty;         // قطعة، متر، علبة…
        public string Description { get; set; } = string.Empty;

        public decimal Quantity { get; set; }       // الرصيد الحالي (لا يقل عن صفر)
        public decimal MinQuantity { get; set; }    // حد التنبيه: إشعار عند النزول تحته
        public decimal AverageCost { get; set; }    // متوسط مرجّح لأسعار الإدخال (ل.س)

        // التوافق (اختياري): أنواع الأجهزة والشركات التي تناسبها القطعة
        public List<SparePartDeviceType> DeviceTypes { get; set; } = [];
        public List<SparePartDeviceCompany> DeviceCompanies { get; set; } = [];

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
