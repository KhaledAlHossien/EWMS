using Domain.Entities.Identity;
using Domain.Enums.Maintenance;

namespace Domain.Entities.Maintenance
{
    /// <summary>سجل طلب الصيانة: من فعل ماذا ومتى (يُحذف مع الطلب)</summary>
    public class MaintenanceRequestActivity
    {
        public int Id { get; set; }

        public int MaintenanceRequestId { get; set; }
        public MaintenanceRequest MaintenanceRequest { get; set; } = null!;

        // من قام بالإجراء
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public MaintenanceActivityType Type { get; set; }

        // نص جاهز للعرض — الحالات جدول يُعدَّل ويُحذف، فنحفظ أسماءها كما كانت لحظة الإجراء
        public string Text { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
