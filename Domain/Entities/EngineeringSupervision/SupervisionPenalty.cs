namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// غرامة تأخير بكتاب قسم العقود. يحسبها النظام من شروط العقد، وتُحفظ كل أرقامها كما كُتبت فيه: كتاب رسمي يُطبع بعد سنين كما كان.
    /// </summary>
    public class SupervisionPenalty
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>التأخير من الإنجاز التعاقدي حتى الانتهاء الفعلي</summary>
        public DateTime DelayFrom { get; set; }
        public DateTime DelayTo { get; set; }
        public int CalendarDays { get; set; }
        public int FridayDays { get; set; }
        /// <summary>من أوامر التغيير المؤرشفة للعقد</summary>
        public int JustifiedDays { get; set; }

        public decimal DailyPercent { get; set; }
        /// <summary>النسبة اليومية تتضاعف كل كم يوماً (فارغ = لا تتضاعف)</summary>
        public int? DoublesEveryDays { get; set; }
        public decimal CapPercent { get; set; }
        /// <summary>ما طُبّق بعد السقف</summary>
        public decimal AppliedPercent { get; set; }

        /// <summary>بعد أوامر التغيير</summary>
        public decimal ContractValue { get; set; }
        /// <summary>مجموع الكشوف النهائية إن عُرف</summary>
        public decimal? StatementsTotal { get; set; }
        /// <summary>الأكبر بين قيمة العقد ومجموع الكشوف النهائية</summary>
        public decimal BaseAmount { get; set; }
        /// <summary>الغرامة بعملة العقد</summary>
        public decimal Amount { get; set; }
    }
}
