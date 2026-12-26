namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>بند في جدول الكميات: تعود إليه بنود العقد، ثم الحصر والكشف وأمر التغيير في المراحل التالية</summary>
    public class SupervisionBoqItem
    {
        public int Id { get; set; }

        public int BoqId { get; set; }
        public SupervisionBoq Boq { get; set; } = null!;

        public int SortOrder { get; set; }
        public string Code { get; set; } = string.Empty;
        /// <summary>الباب أو الاختصاص (مدني، كهرباء…)</summary>
        public string? Section { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal? EstimatedUnitPrice { get; set; }
    }
}
