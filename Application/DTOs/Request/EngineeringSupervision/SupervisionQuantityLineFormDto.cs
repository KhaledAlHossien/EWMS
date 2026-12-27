namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>كميات بند من العقد كما كتبها كل طرف؛ واحدة منها على الأقل</summary>
    public class SupervisionQuantityLineFormDto
    {
        public int ContractItemId { get; set; }
        /// <summary>كمية فريق التنفيذ</summary>
        public decimal? ExecutionQuantity { get; set; }
        /// <summary>كمية فريق الإشراف — هي المعتمدة في الحساب إن كُتبت، وإلا كمية فريق التنفيذ</summary>
        public decimal? SupervisionQuantity { get; set; }
        /// <summary>قياس فريق المساحة: في الحصر الفعلي وحده، وهو المعتمد فيه (ولا تُحفظ فيه كميتا فريقي التنفيذ والإشراف)</summary>
        public decimal? SurveyQuantity { get; set; }
        /// <summary>كمية المقاول: للمقارنة، ولا تُحسب وحدها</summary>
        public decimal? ContractorQuantity { get; set; }
        public string? Note { get; set; }
    }
}
