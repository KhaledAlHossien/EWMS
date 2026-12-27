namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>محضر تسليم أعمال منفذة جاهزة للاستثمار إلى الجهة المستفيدة (PC_05): كلها أو جزء منها</summary>
    public class SupervisionInvestmentHandover
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>نهائي، وإلا مرحلي (جزء من الأعمال)</summary>
        public bool IsFinal { get; set; }
        /// <summary>بيان الأعمال المسلَّمة، كل عمل في سطر</summary>
        public string Works { get; set; } = string.Empty;
        /// <summary>الملاحظات وحالة الأعمال عند التسليم</summary>
        public string? Condition { get; set; }

        // يوقّعان على الورق
        public string? DelivererName { get; set; }
        public string? DelivererTitle { get; set; }
        public string? ReceiverName { get; set; }
        public string? ReceiverTitle { get; set; }
    }
}
