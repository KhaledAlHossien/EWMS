namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// مطابقة الكميات المعتمدة ميدانياً مع الكشوف المالية (PC_04_01): ومنها ما يُحسم من المقاول وما يُضاف له. أرقامها تُجمَّد عند
    /// إرسالها للتوقيع، فلا يغيّرها محضر أو سعر يُعدَّل بعدها.
    /// </summary>
    public class SupervisionPriceMatch
    {
        /// <summary>رقم الوثيقة نفسه</summary>
        public int DocumentId { get; set; }
        public SupervisionDocument Document { get; set; } = null!;

        /// <summary>تقرير الكميات المعتمد: الحصر الفعلي PC_03_02، أو آخر محضر حصر</summary>
        public int QuantityReportId { get; set; }
        public SupervisionQuantityReport QuantityReport { get; set; } = null!;

        /// <summary>عدد الكشوف المالية، ورقم النهائي منها وتاريخه (تُكتب حتى يصل نموذج الكشف ST_01)</summary>
        public int StatementsCount { get; set; }
        public string? FinalStatementNumber { get; set; }
        public DateTime? FinalStatementDate { get; set; }

        public List<SupervisionPriceMatchLine> Lines { get; set; } = [];
    }
}
