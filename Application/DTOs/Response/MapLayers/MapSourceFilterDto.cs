namespace Application.DTOs.Response.MapLayers
{
    public class MapSourceFilterDto
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public List<MapSourceOptionDto> Options { get; set; } = [];
    }
}
