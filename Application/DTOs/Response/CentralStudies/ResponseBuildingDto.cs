namespace Application.DTOs.Response.CentralStudies
{
    public class ResponseBuildingDto
    {
        public int BuildingType { get; set; }
        public string BuildingTypeName { get; set; } = string.Empty;
        /// <summary>عدد أسطر التفاصيل (المباني المختلفة)</summary>
        public int BuildingCount { get; set; }
        /// <summary>مجموع التكرارات: عدد المباني الفعلي مع التكرار</summary>
        public int TotalRepetitions { get; set; }
        /// <summary>المساحة كاملة: مجموع (المساحة × التكرار)</summary>
        public decimal BuildingsArea { get; set; }
        public List<ResponseBuildingDetailDto> Details { get; set; } = [];
    }
}
