using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.Acceptances
{
    /// <summary>ما تغيّر في محضر استلام لسجل النشاط</summary>
    public static class SupervisionAcceptanceChanges
    {
        public static SupervisionChanges Between(SupervisionAcceptanceDto before, SupervisionAcceptanceDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("قرار اللجنة", before.CommitteeNumber, after.CommitteeNumber)
                .Add("يوم الكشف", before.InspectionDate, after.InspectionDate)
                .Add("النتيجة", before.ResultName, after.ResultName)
                .AddLong("ملاحظات اللجنة", before.CommitteeNotes, after.CommitteeNotes)
                .Add("بداية الضمان", before.WarrantyStart, after.WarrantyStart)
                .Add("نهاية الضمان", before.WarrantyEnd, after.WarrantyEnd)
                .Add("المقاول الموقّع", before.ContractorSignerName, after.ContractorSignerName)
                .Add("مندوب الجهة المالكة", before.OwnerDelegateName, after.OwnerDelegateName)
                .Add("رقم المطالبة", before.ClaimNumber, after.ClaimNumber)
                .Add("تاريخ المطالبة", before.ClaimDate, after.ClaimDate);
    }
}
