namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>بند في أمر التغيير: من العقد (contractItemId) بسعره نفسه، أو جديد من جدول الكميات (boqItemId)، أو جديد يُكتب نصه</summary>
    public class SupervisionContractChangeLineFormDto
    {
        public int? ContractItemId { get; set; }

        /// <summary>بند جديد أصله في النسخة المعمول بها من جدول الكميات: كوده ووصفه ووحدته منه</summary>
        public int? BoqItemId { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public string? Unit { get; set; }
        /// <summary>سعر البند الجديد وتعليله؛ وبند العقد يبقى بسعره فيُهمل ما يُرسل</summary>
        public decimal? UnitPrice { get; set; }
        public string? PriceReason { get; set; }

        /// <summary>الزيادة (+) أو النقص (−)؛ وللبند الجديد كميته</summary>
        public decimal QuantityChange { get; set; }
    }
}
