using Domain.Entities.DeviceInventory;
using Domain.Entities.Identity;
using Domain.Entities.Organization;

namespace Domain.Entities.MapLayers
{
    /// <summary>
    /// سجل طبقة على موقع: معلومات الفرع عن الموقع. يحمل قسم وفرع من أدخله (الفرع = فرع الطبقة)،
    /// وهما حدّ العرض والإدارة (قسمي / فرعي). القيم JSON مفاتيحها معرّفات الحقول، فإعادة تسمية الحقل لا تمسّها.
    /// </summary>
    public class MapEntry
    {
        public int Id { get; set; }
        public int LayerId { get; set; }
        public MapLayer Layer { get; set; } = null!;
        public int SiteId { get; set; }
        public Site Site { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        /// <summary>{"&lt;fieldId&gt;": قيمة} — يتحقق منها الخادم حسب حقول الطبقة</summary>
        public string Values { get; set; } = "{}";

        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public int? UpdatedByUserId { get; set; }
        public User? UpdatedByUser { get; set; }
        public DateTime? UpdatedAt { get; set; }

        /// <summary>ملفات حقول «ملفات» في هذا السجل (تُحذف معه)</summary>
        public ICollection<MapEntryFile> Files { get; set; } = new List<MapEntryFile>();

        public byte[] RowVersion { get; set; } = [];
    }
}
