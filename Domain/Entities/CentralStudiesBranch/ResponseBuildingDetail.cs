using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    public class ResponseBuildingDetail
    {
        public int Id { get; set; }
        public int ResponseId { get; set; }
        public StudyBuildingType BuildingType { get; set; }
        public int SortOrder { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Function { get; set; } = string.Empty;
        /// <summary>مساحة المبنى الواحد</summary>
        public decimal Area { get; set; }
        /// <summary>عدد تكرارات المبنى (1 على الأقل): المساحة كاملة = المساحة × التكرار، وكذلك كلفته</summary>
        public int Repetitions { get; set; } = 1;
        public string? Note { get; set; }
    }
}
