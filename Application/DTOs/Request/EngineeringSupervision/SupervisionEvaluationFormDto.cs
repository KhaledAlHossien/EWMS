namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>بطاقة تقييم أداء مقاول في عقد</summary>
    public class SupervisionEvaluationFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        public string? Summary { get; set; }
        public string? SiteEngineerName { get; set; }
        /// <summary>المهندس المشرف على القطاع</summary>
        public string? SupervisingEngineerName { get; set; }
        /// <summary>1 الاستمرار بالتعاقد، 2 الاستمرار مع إنذار، 3 تقليص الأعمال، 4 إيقاف التعاقد</summary>
        public int Recommendation { get; set; }
        /// <summary>علامات البنود كاملة (بند غاب عنها = لم يُقيَّم بعد)؛ null = بلا تغيير</summary>
        public List<SupervisionEvaluationScoreFormDto>? Scores { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
