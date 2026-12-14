namespace Application.DTOs.Request.CentralStudies
{
    /// <summary>إشعار الرد — AssignmentId عند الإنشاء فقط. الأجزاء تُستبدل كاملة عند كل حفظ</summary>
    /// <summary>جزء القسم المتابع من إشعار الرد (الإنشاء والتعديل): يملؤه موظفو القسم المتابع للتكليف</summary>
    public class StudyResponseFormDto
    {
        public int AssignmentId { get; set; }
        public DateTime ResponseDate { get; set; }
        /// <summary>مدير المشروع المقترح (اختياري): موظف أو اسم من خارج النظام، لا الاثنان</summary>
        public int? ProposedManagerUserId { get; set; }
        public string? ProposedExternalManagerName { get; set; }
        /// <summary>1 قبول، 2 تعديل، 3 غير متاح</summary>
        public int Recommendation { get; set; }
        /// <summary>مساحة الموقع العام (حقل واحد للرد)</summary>
        public decimal? SiteArea { get; set; }
        /// <summary>ملاحظة بجانب مساحة الموقع العام (اختيارية)</summary>
        public string? SiteNote { get; set; }
        /// <summary>التكلفة المبدئية (حقل واحد للرد، بجانب جدول البنود)</summary>
        public decimal? InitialCost { get; set; }
        public bool CostsInUsd { get; set; }
        public decimal? UsdToSypRate { get; set; }
        public List<ResponseBuildingFormDto> Buildings { get; set; } = [];
        public List<ResponseCostItemFormDto> CostItems { get; set; } = [];
        public byte[]? RowVersion { get; set; }
    }
}
