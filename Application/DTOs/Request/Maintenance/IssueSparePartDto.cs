namespace Application.DTOs.Request.Maintenance
{
    /// <summary>صرف قطعة على طلب صيانة</summary>
    public class IssueSparePartDto
    {
        public int SparePartId { get; set; }
        public decimal Quantity { get; set; }
    }
}
