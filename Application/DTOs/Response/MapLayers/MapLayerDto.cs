namespace Application.DTOs.Response.MapLayers
{
    public class MapLayerDto
    {
        /// <summary>معرّف ثابت للطبقة داخل الخريطة (مثل "devices")</summary>
        public string Key { get; set; } = string.Empty;
        /// <summary>"devices" = تركيبات الأجهزة، "entries" = طبقة يعرّفها الفرع (سجلات على المواقع)</summary>
        public string Kind { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        /// <summary>#RRGGBB — فارغ = لون الواجهة الافتراضي</summary>
        public string Color { get; set; } = string.Empty;
        /// <summary>وحدة العدّ في الموقع: «تركيب»، «سجل»…</summary>
        public string Unit { get; set; } = string.Empty;
        public List<MapSiteDto> Sites { get; set; } = [];
        public int SitesWithoutCoordinates { get; set; }
    }
}
