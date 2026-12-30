namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>ما يحتاجه نموذج أمر التغيير من العقد: قيمته ومدته الآن، وحدّه، وبنوده، وما يصلح بنداً جديداً من جدول الكميات</summary>
    public class SupervisionChangeFormDataDto
    {
        public int ContractId { get; set; }
        public string? Number { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
        /// <summary>الأصلية، ثم بعد أوامر التغيير المعتمدة</summary>
        public decimal Value { get; set; }
        public decimal CurrentValue { get; set; }
        public int DurationDays { get; set; }
        public int CurrentDurationDays { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        /// <summary>أيام مبررة في أوامر معتمدة سابقة</summary>
        public int JustifiedDays { get; set; }
        public SupervisionChangeLimitDto Limit { get; set; } = new();

        /// <summary>عقد بلا بنود: يُكتب مبلغ التغيير (valueChange) بدل البنود</summary>
        public bool IsLumpSum { get; set; }
        /// <summary>عقد مفسوخ: لا بنود ولا تمديد</summary>
        public bool OnlyJustifiedDays { get; set; }

        /// <summary>بنود العقد بكمياتها وأسعارها الآن</summary>
        public List<SupervisionContractItemDto> Items { get; set; } = [];
        /// <summary>بنود النسخة المعمول بها من جدول الكميات غير الموجودة في العقد (وسعرها التقديري لمن يراه)</summary>
        public List<SupervisionBoqItemDto> BoqItems { get; set; } = [];
        public string? BoqCurrencyName { get; set; }
    }
}
