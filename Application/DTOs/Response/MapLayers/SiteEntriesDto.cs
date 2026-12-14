namespace Application.DTOs.Response.MapLayers
{
    /// <summary>
    /// معلومات الفروع عن موقع: السجلات التي أراها، والطبقات الفعّالة التي أستطيع الإضافة إليها (مع حقولها الظاهرة)،
    /// وطبقات السجلات المعروضة وإن كانت معطّلة (IsActive=false: للقراءة فقط).
    /// </summary>
    public class SiteEntriesDto
    {
        public List<MapLayerDefinitionDto> Layers { get; set; } = [];
        public List<MapEntryDto> Entries { get; set; } = [];
        public bool CanCreate { get; set; }
    }
}
