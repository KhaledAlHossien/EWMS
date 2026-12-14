using System.Text.Json;

namespace Application.DTOs.Response.MapLayers
{
    public class MapEntryDto
    {
        public int Id { get; set; }
        public int LayerId { get; set; }
        public string LayerName { get; set; } = string.Empty;
        public string LayerColor { get; set; } = string.Empty;
        public int SiteId { get; set; }
        public string SiteName { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        /// <summary>القيم كما حُفظت: {"&lt;fieldId&gt;": قيمة}</summary>
        public Dictionary<string, JsonElement> Values { get; set; } = new();
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string UpdatedByName { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
        /// <summary>ملفات حقول «ملفات» (كل ملف يحمل FieldId)</summary>
        public List<MapEntryFileDto> Files { get; set; } = [];
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
