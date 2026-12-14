namespace Application.DTOs.Response.MapLayers
{
    /// <summary>قائمة اختيار الفرع في الخريطة</summary>
    public class MapBranchOptionDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool HasMapData { get; set; }
    }
}
