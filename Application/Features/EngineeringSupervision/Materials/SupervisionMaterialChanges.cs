using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.Materials
{
    /// <summary>ما تغيّر في تقرير مطابقة مواد لسجل النشاط؛ والمواد بأعدادها</summary>
    public static class SupervisionMaterialChanges
    {
        public static SupervisionChanges Between(SupervisionMaterialReportDto before, SupervisionMaterialReportDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("المستودع", before.WarehouseName, after.WarehouseName)
                .Add("مستلم المواد", before.ReceivedByName, after.ReceivedByName)
                .Add("تاريخ الاستلام", before.ReceivedDate, after.ReceivedDate)
                .Add("رقم تقرير المواد المسحوبة", before.WithdrawalReportNumber, after.WithdrawalReportNumber)
                .Add("تاريخ تقرير المواد المسحوبة", before.WithdrawalReportDate, after.WithdrawalReportDate)
                .Add("رقم تقرير لجنة الرقابة", before.ControlReportNumber, after.ControlReportNumber)
                .Add("تاريخ تقرير لجنة الرقابة", before.ControlReportDate, after.ControlReportDate)
                .Add("محضر الحصر", before.QuantityReportNumber, after.QuantityReportNumber)
                .AddRows("المواد", before.Lines.ToDictionary(l => l.SortOrder, Values), after.Lines.ToDictionary(l => l.SortOrder, Values));

        private static (string?, string, string, decimal, decimal, decimal, decimal?, string?) Values(SupervisionMaterialLineDto line) =>
            (line.MaterialCode, line.Material, line.Unit, line.WithdrawnQuantity, line.ExecutedQuantity, line.ReturnedQuantity, line.UnitPrice, line.ProposedAction);
    }
}
