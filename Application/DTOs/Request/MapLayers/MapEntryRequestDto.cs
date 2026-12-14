using System.Text.Json;

namespace Application.DTOs.Request.MapLayers
{
    public class MapEntryRequestDto
    {
        public int LayerId { get; set; }
        public int SiteId { get; set; }
        /// <summary>
        /// {"&lt;fieldId&gt;": قيمة} — نص، رقم، تاريخ yyyy-MM-dd، خيار من القائمة، أو true/false.
        /// حقل الملفات: مصفوفة معرّفات ملفاته (المرفوعة معلّقةً من MapEntries/Files والموجودة) = قائمته الكاملة بعد الحفظ.
        /// </summary>
        public Dictionary<string, JsonElement> Values { get; set; } = new();
        /// <summary>القسم المالك (لمن يملك نظرة المؤسسة أو ViewBranchMapEntries، ضمن فرع الطبقة) — فارغ = قسم من يضيف</summary>
        public int? DepartmentId { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
