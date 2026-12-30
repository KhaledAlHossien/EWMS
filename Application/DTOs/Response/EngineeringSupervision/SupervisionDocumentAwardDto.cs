namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>كتاب الترسية الذي يُخطر به: ما يُطبع منه على الإخطار، ولو لم يملك قارئه عرض العمليات</summary>
    public class SupervisionDocumentAwardDto
    {
        public int DocumentId { get; set; }
        /// <summary>رقم ورقته، وإلا رقم النظام</summary>
        public string Number { get; set; } = string.Empty;
        public DateTime DocumentDate { get; set; }
        public string WinnerName { get; set; } = string.Empty;
        public string? WinnerCompany { get; set; }
        public decimal Value { get; set; }
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;
        public int DurationDays { get; set; }
    }
}
