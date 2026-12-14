using Domain.Entities.Identity;
using Domain.Enums.Maintenance;

namespace Domain.Entities.Maintenance
{
    /// <summary>حركة مخزون — سجل لا يُحذف ولا يُعدَّل. الكمية موجبة للداخل وسالبة للخارج.</summary>
    public class SparePartMovement
    {
        public int Id { get; set; }

        public int SparePartId { get; set; }
        public SparePart SparePart { get; set; } = null!;

        public SparePartMovementType Type { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }       // سعر الوحدة في هذه الحركة
        public decimal BalanceAfter { get; set; }   // الرصيد بعد الحركة

        // تاريخ الحركة: تاريخ الاستلام للإدخال (يدخله المستخدم)، ووقت التنفيذ لغيره
        public DateTime Date { get; set; }
        public string Note { get; set; } = string.Empty;   // المصدر عند الإدخال، السبب عند التسوية

        // طلب الصيانة للصرف والإرجاع
        public int? MaintenanceRequestId { get; set; }
        public MaintenanceRequest? MaintenanceRequest { get; set; }

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public DateTime CreatedAt { get; set; }
    }
}
