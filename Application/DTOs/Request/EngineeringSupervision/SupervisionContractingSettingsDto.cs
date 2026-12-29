namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>ما تبدأ به كل عملية تعاقد جديدة في الفرع. الشكل نفسه في الإعدادات إدخالاً وعرضاً؛ وما أُعلن لا يتغير بتغييرها</summary>
    public class SupervisionContractingSettingsDto
    {
        /// <summary>أقل مدة إعلان بالأيام؛ الأقصر منها بقرار معلل</summary>
        public int MinAnnouncementDays { get; set; }
        /// <summary>التزام العارض بعرضه بعد انتهاء التقديم، بالأيام</summary>
        public int OfferValidityDays { get; set; }
        /// <summary>حد النجاح من مجموع علامات الوثائق (مجموع بطاقة التحليل الفني 100)</summary>
        public decimal DocsPassScore { get; set; }
        /// <summary>حد النجاح من مجموع علامات المغلف الفني</summary>
        public decimal TechnicalPassScore { get; set; }
        /// <summary>وزن العلامة الفنية % في المسار متعدد المراحل، والباقي للمالية</summary>
        public decimal TechnicalWeightPercent { get; set; }
        /// <summary>مهلة الاعتراض بين النتائج الفنية وفتح المالي؛ 0 = بلا مهلة</summary>
        public int ObjectionDays { get; set; }
        /// <summary>مدة عمل لجنتي الفض بالأشهر منذ قرار تشكيلهما</summary>
        public int CommitteeValidityMonths { get; set; }
        /// <summary>مهلة إنجاز كل خطوة في التعاقد بالأيام، وما زاد عليها متعثر في لوحة التعاقد. فارغة عند الحفظ = تبقى كما هي</summary>
        public int? StepTargetDays { get; set; }
    }
}
