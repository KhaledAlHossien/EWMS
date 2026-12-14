using Domain.Entities.Identity;
using Domain.Entities.Organization;

namespace Domain.Entities.MapLayers
{
    /// <summary>
    /// طبقة خريطة يعرّفها فرع (الإصدار 1.2.0، قرار المستخدم 2026-10-11): نوع معلومات يسجّله الفرع على المواقع،
    /// بحقول تُعرَّف من الواجهة بلا برمجة. الطبقة ملك الفرع ويستعملها كل أقسامه؛ كل سجل يحمل قسم من أدخله.
    /// </summary>
    public class MapLayer
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public string Name { get; set; } = string.Empty;          // فريد داخل الفرع
        public string Description { get; set; } = string.Empty;
        /// <summary>لون نقاط الطبقة على الخريطة #RRGGBB</summary>
        public string Color { get; set; } = "#2563EB";
        /// <summary>عدة سجلات للموقع الواحد (مثل «الموظفون» أو «المشاريع») أم سجل واحد (مثل «بيانات القطعة»)</summary>
        public bool AllowMultiple { get; set; }
        public int SortOrder { get; set; }
        /// <summary>المعطّلة لا تظهر على الخريطة ولا في نماذج الإضافة، وتبقى سجلاتها</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// مصدر النقاط: فارغ = إدخال يدوي (حقول وسجلات)، أو مفتاح مزوّد من بيانات النظام (مثل "devices" = التركيبات)
        /// تُقرأ نقاطه من جدول الميزة نفسها بلا إدخال. لا يتغير بعد الإنشاء.
        /// </summary>
        public string Source { get; set; } = string.Empty;
        /// <summary>فلتر المزوّد JSON: {"category":["كاميرا"],"status":["1"]} — المفتاح الفارغ = الكل</summary>
        public string SourceFilter { get; set; } = "{}";

        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public ICollection<MapLayerField> Fields { get; set; } = new List<MapLayerField>();
        public byte[] RowVersion { get; set; } = [];
    }
}
