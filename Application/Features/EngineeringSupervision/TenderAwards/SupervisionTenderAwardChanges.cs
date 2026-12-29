using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.TenderAwards
{
    /// <summary>ما تغيّر في كتاب ترسية لسجل النشاط</summary>
    public static class SupervisionTenderAwardChanges
    {
        public static SupervisionChanges Between(SupervisionTenderAwardDto before, SupervisionTenderAwardDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("الفائز", before.WinnerName, after.WinnerName)
                .Add("الاحتياط", before.ReserveName, after.ReserveName)
                .Add("القيمة", (decimal?)before.Value, after.Value)
                .Add("المدة بالأيام", (int?)before.DurationDays, after.DurationDays);
    }
}
