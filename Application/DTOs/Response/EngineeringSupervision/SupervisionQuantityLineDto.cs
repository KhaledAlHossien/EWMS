namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionQuantityLineDto
    {
        /// <summary>0 = سطر قالب لبند لم يُكتب في المحضر</summary>
        public int Id { get; set; }
        public int ContractItemId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        /// <summary>كمية البند في العقد</summary>
        public decimal ContractQuantity { get; set; }

        public decimal? ExecutionQuantity { get; set; }
        public decimal? SupervisionQuantity { get; set; }
        /// <summary>قياس فريق المساحة في الحصر الفعلي</summary>
        public decimal? SurveyQuantity { get; set; }
        public decimal? ContractorQuantity { get; set; }
        public string? Note { get; set; }

        /// <summary>المعتمدة في الحساب: كمية المساحة وإلا الإشراف وإلا التنفيذ؛ null = كتبها المقاول وحده</summary>
        public decimal? MeasuredQuantity { get; set; }
        /// <summary>المنفَّذ من البند قبل هذا المحضر (من المحاضر المؤرشفة الأقدم فترةً) وبعده</summary>
        public decimal PreviousQuantity { get; set; }
        public decimal TotalQuantity { get; set; }
        /// <summary>ما زاد على كمية العقد بعد هذا المحضر</summary>
        public decimal OverrunQuantity { get; set; }
    }
}
