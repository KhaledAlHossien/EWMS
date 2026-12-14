namespace Application.DTOs.Response.MapLayers
{
    public class MapSiteDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string GovernorateCode { get; set; } = string.Empty;
        public string GovernorateName { get; set; } = string.Empty;
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public int InstallationsCount { get; set; }
        public int DeviceTypesCount { get; set; }   // عدد أنواع الأجهزة المختلفة في الموقع
        /// <summary>عدد سجلات الطبقة على الموقع (طبقات الفروع)</summary>
        public int EntriesCount { get; set; }
        /// <summary>عدد عناصر الطبقة في الموقع بوحدتها (تركيبات، سجلات…) — العدد العام لكل الطبقات</summary>
        public int Count { get; set; }
    }
}
