namespace Application.DTOs.Response.MapLayers
{
    public class MapLayerDefinitionDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public bool AllowMultiple { get; set; }
        public bool IsActive { get; set; }
        public int SortOrder { get; set; }
        /// <summary>فارغ = إدخال يدوي؛ وإلا مفتاح مزوّد من بيانات النظام</summary>
        public string Source { get; set; } = string.Empty;
        public string SourceTitle { get; set; } = string.Empty;
        public Dictionary<string, List<string>> SourceFilter { get; set; } = new();
        public int EntriesCount { get; set; }
        public List<MapLayerFieldDto> Fields { get; set; } = [];
        public byte[] RowVersion { get; set; } = [];
    }
}
