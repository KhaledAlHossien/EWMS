namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>أثر أمر تغيير على عقده: قبله وبعده. يُحسب من العقد كما هو الآن حتى اعتماد الأمر، ثم يبقى كما كان يوم اعتماده</summary>
    public class SupervisionChangeCalculationDto
    {
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
        /// <summary>القيمة الأصلية التي يُحسب منها الحد</summary>
        public decimal ContractValue { get; set; }
        public decimal ValueBefore { get; set; }
        public decimal ValueChange { get; set; }
        public decimal ValueAfter { get; set; }

        /// <summary>المدة بالأيام، والإنجاز التعاقدي</summary>
        public int DurationBefore { get; set; }
        public int ExtensionDays { get; set; }
        public int DurationAfter { get; set; }
        public DateTime? PlannedEndBefore { get; set; }
        public DateTime? PlannedEndAfter { get; set; }
        /// <summary>أيام مبررة في هذا الأمر، تُطرح من أيام الغرامة ولا تمدّد العقد</summary>
        public int JustifiedDays { get; set; }

        /// <summary>كل أوامر العقد المعتمدة مع هذا الأمر</summary>
        public SupervisionChangeLimitDto Limit { get; set; } = new();
        /// <summary>يغيّر قيمة العقد أو مدته: تلزمه دراسة تبريرية قبل إرساله (مرفق من النوع 5) وملحق عقد بعد اعتماده</summary>
        public bool NeedsJustification { get; set; }

        /// <summary>في التفاصيل والمعاينة فقط</summary>
        public List<SupervisionContractChangeLineDto> Lines { get; set; } = [];
    }
}
