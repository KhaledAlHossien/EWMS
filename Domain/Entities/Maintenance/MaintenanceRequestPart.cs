using Domain.Entities.Identity;

namespace Domain.Entities.Maintenance
{
    /// <summary>قطعة مصروفة على طلب صيانة — سعرها مثبَّت لحظة الصرف (لا يتغيّر بتغيّر سعر القطعة لاحقاً)</summary>
    public class MaintenanceRequestPart
    {
        public int Id { get; set; }

        public int MaintenanceRequestId { get; set; }
        public MaintenanceRequest MaintenanceRequest { get; set; } = null!;

        public int SparePartId { get; set; }
        public SparePart SparePart { get; set; } = null!;

        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }

        public int IssuedById { get; set; }
        public User IssuedBy { get; set; } = null!;
        public DateTime IssuedAt { get; set; }
    }
}
