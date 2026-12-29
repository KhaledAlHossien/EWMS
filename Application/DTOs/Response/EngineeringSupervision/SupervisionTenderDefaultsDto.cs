using Application.DTOs.Request.EngineeringSupervision;

namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>ما يبدأ به طلب تعاقد جديد لمشروع في مسار</summary>
    public class SupervisionTenderDefaultsDto
    {
        public int OfferValidityDays { get; set; }
        public decimal DocsPassScore { get; set; }
        public decimal? TechnicalPassScore { get; set; }
        public decimal? TechnicalWeightPercent { get; set; }
        /// <summary>أقل مدة إعلان بلا قرار معلل؛ 0 للمباشر</summary>
        public int MinAnnouncementDays { get; set; }
        public SupervisionTermsDto Terms { get; set; } = new();
        public List<SupervisionTenderCriterionDto> Criteria { get; set; } = [];
        /// <summary>يُضاف عند الحاجة: المعدات والآليات</summary>
        public List<SupervisionTenderCriterionDto> OptionalCriteria { get; set; } = [];
    }
}
