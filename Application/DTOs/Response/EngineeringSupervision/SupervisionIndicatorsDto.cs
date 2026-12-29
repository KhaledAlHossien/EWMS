namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>مؤشرات التعاقد في فترة مقارنةً بالفترة التي قبلها</summary>
    public class SupervisionIndicatorsDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        /// <summary>الفترة السابقة: العدد نفسه من الأشهر لفترة من أشهر كاملة، وإلا العدد نفسه من الأيام</summary>
        public DateTime PreviousFrom { get; set; }
        public DateTime PreviousTo { get; set; }
        /// <summary>فارغ = كل الفروع (نظرة المؤسسة)</summary>
        public int? BranchId { get; set; }
        public string? BranchName { get; set; }
        public List<SupervisionIndicatorSectionDto> Sections { get; set; } = [];
    }
}
