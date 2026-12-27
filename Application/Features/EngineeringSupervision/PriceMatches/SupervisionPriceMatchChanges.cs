using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.PriceMatches
{
    /// <summary>ما تغيّر في مطابقة الكشوف لسجل النشاط</summary>
    public static class SupervisionPriceMatchChanges
    {
        public static SupervisionChanges Between(SupervisionPriceMatchDto before, SupervisionPriceMatchDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("تقرير الكميات المعتمد", before.QuantityReportNumber, after.QuantityReportNumber)
                .Add("عدد الكشوف", before.StatementsCount, after.StatementsCount)
                .Add("رقم الكشف النهائي", before.FinalStatementNumber, after.FinalStatementNumber)
                .Add("تاريخ الكشف النهائي", before.FinalStatementDate, after.FinalStatementDate)
                .AddRows("كميات الكشوف", Statements(before), Statements(after));

        private static Dictionary<int, (decimal, string?)> Statements(SupervisionPriceMatchDto dto) =>
            dto.Lines.Where(l => l.StatementsQuantity > 0 || l.Note != null).ToDictionary(l => l.ContractItemId, l => (l.StatementsQuantity, l.Note));
    }
}
