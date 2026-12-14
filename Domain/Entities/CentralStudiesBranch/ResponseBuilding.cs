using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>بيانات المباني: سطر لكل نوع بناء (المفتاح الرد + النوع ⇒ ثلاثة أسطر كحد أقصى)</summary>
    public class ResponseBuilding
    {
        public int ResponseId { get; set; }
        public StudyBuildingType BuildingType { get; set; }
        /// <summary>عدد أسطر التفاصيل (المباني المختلفة)، لا يشمل التكرار</summary>
        public int BuildingCount { get; set; }
        /// <summary>المساحة كاملة: مجموع (مساحة المبنى × عدد تكراراته)، يحسبها الخادم</summary>
        public decimal BuildingsArea { get; set; }
        public List<ResponseBuildingDetail> Details { get; set; } = [];
    }
}
