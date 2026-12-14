namespace Application.DTOs.Request.CentralStudies
{
    public class ResponseBuildingFormDto
    {
        /// <summary>1 إعادة تأهيل، 2 إنشاء جديد، 3 إعادة تأهيل جزئي (سطر واحد لكل نوع)</summary>
        public int BuildingType { get; set; }
        public int BuildingCount { get; set; }
        public decimal BuildingsArea { get; set; }
        public List<ResponseBuildingDetailFormDto> Details { get; set; } = [];
    }
}
