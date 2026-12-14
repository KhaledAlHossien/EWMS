namespace Application.DTOs.Response.MapLayers
{
    /// <summary>مزوّد من بيانات النظام يمكن أن تُبنى منه طبقة، بفلاتره من بيانات الفرع</summary>
    public class MapSourceDto
    {
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public List<MapSourceFilterDto> Filters { get; set; } = [];
    }
}
