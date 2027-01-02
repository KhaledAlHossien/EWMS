using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.TenderSessions
{
    /// <summary>ما تغيّر في محضر جلسة لسجل النشاط</summary>
    public static class SupervisionTenderSessionChanges
    {
        public static SupervisionChanges Between(SupervisionTenderSessionDto before, SupervisionTenderSessionDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("اللجنة", before.CommitteeNumber, after.CommitteeNumber)
                .Add("وقت الجلسة", before.HeldAt.ToString("yyyy/MM/dd HH:mm"), after.HeldAt.ToString("yyyy/MM/dd HH:mm"))
                .Add("المكان", before.Place, after.Place)
                .Add("المراقب", before.ObserverName, after.ObserverName)
                .Add("عدد المغلفات مطابق", YesNo(before.CountMatches), YesNo(after.CountMatches))
                .Add("لا محروم بين العارضين", YesNo(before.NoBanned), YesNo(after.NoBanned))
                .Add("لا قرابة", YesNo(before.NoKinship), YesNo(after.NoKinship))
                .Add("العرض الموصى به", before.RecommendedName, after.RecommendedName)
                .Add("بالإجماع", YesNo(before.IsUnanimous), YesNo(after.IsUnanimous))
                .Add("فُضّت العروض بالتسلسل", YesNo(before.OpenedInOrder), YesNo(after.OpenedInOrder))
                .Add("تحققت اللجنة من الحسابات", YesNo(before.PricesVerified), YesNo(after.PricesVerified));

        private static string? YesNo(bool? value) => value == null ? null : value.Value ? "نعم" : "لا";
    }
}
