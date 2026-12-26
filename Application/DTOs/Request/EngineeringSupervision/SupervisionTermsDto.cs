using Domain.Entities.EngineeringSupervision;

namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>
    /// الشروط المالية والمدد (النسب مئوية: 1 = ‎1%). الشكل نفسه في إعدادات الفرع وفي العقد، إدخالاً وعرضاً.
    /// penaltyDoublesEveryDays فارغ = لا تتضاعف الغرامة؛ maxDelayDays فارغ = بلا حد.
    /// </summary>
    public class SupervisionTermsDto : ISupervisionTerms
    {
        public decimal DailyPenaltyPercent { get; set; }
        public int? PenaltyDoublesEveryDays { get; set; }
        public decimal PenaltyCapPercent { get; set; }
        public int? MaxDelayDays { get; set; }
        public decimal FinalGuaranteePercent { get; set; }
        public decimal RetentionPercent { get; set; }
        public decimal ChangeLimitPercent { get; set; }
        public int WarrantyMonths { get; set; }
    }
}
