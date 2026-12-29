namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>تقييم مغلف (الوثائق أو الفني): النتيجة يحسبها الخادم من العلامات والشروط اللازمة وحد النجاح</summary>
    public class SupervisionBidEvaluationDto
    {
        /// <summary>علامة كل معيار من معايير المرحلة؛ تلزم كلها ما لم تستبعده اللجنة بسبب</summary>
        public List<SupervisionBidScoreFormDto>? Scores { get; set; }
        /// <summary>سبب استبعاد تقرره اللجنة ولو بلغت علامته الحد (محروم، مغلف مفتوح، وثيقة مزوّرة…)</summary>
        public string? ExclusionReason { get; set; }
        /// <summary>للوثائق: بطاقة متطلبات المقاول؛ null = بلا تغيير</summary>
        public List<SupervisionChecklistAnswerFormDto>? Answers { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
