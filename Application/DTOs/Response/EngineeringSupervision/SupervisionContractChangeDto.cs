namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>أمر تغيير: رأس الوثيقة وأثره وبنوده، وملحق العقد الصادر عنه</summary>
    public class SupervisionContractChangeDto : SupervisionChangeCalculationDto, ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();

        /// <summary>ترتيبه بين أوامر العقد المعتمدة (1، 2…)؛ null حتى يُعتمد</summary>
        public int? Sequence { get; set; }
        public int RequestedBy { get; set; }
        public string RequestedByName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string? ExceptionalDecision { get; set; }
        public string? ExceptionalReason { get; set; }
        public int LinesCount { get; set; }
        /// <summary>رُفعت دراسته التبريرية</summary>
        public bool HasJustification { get; set; }

        /// <summary>ملحق العقد الصادر عنه، ولو مسودة</summary>
        public SupervisionDocumentPickDto? Annex { get; set; }
        /// <summary>معتمد، ويغيّر القيمة أو المدة، ولا ملحق له بعد</summary>
        public bool CanAddAnnex { get; set; }
    }
}
