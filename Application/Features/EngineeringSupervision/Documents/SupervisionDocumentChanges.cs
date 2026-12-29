using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>ما تغيّر في رأس وثيقة لسجل النشاط (والأنواع المفصّلة تضيف حقولها إلى النتيجة نفسها)</summary>
    public static class SupervisionDocumentChanges
    {
        public static SupervisionChanges Between(SupervisionDocumentDto before, SupervisionDocumentDto after) => new SupervisionChanges()
            .Add("المصدر", before.SourceName, after.SourceName)
            .Add("رقم الورقة", before.PaperNumber, after.PaperNumber)
            .Add("تاريخ الوثيقة", before.DocumentDate, after.DocumentDate)
            .Add("تاريخ تسليم الموقع", before.SiteHandoverDate, after.SiteHandoverDate)
            .Add("التاريخ المعتمد", before.EffectiveDate, after.EffectiveDate)
            .Add(after.Tender == null ? "مدة العمل حتى" : "المهلة حتى", before.ValidUntil, after.ValidUntil)
            .Add("الأسماء", People(before.People), People(after.People))
            .Add("أعضاء اللجنة", Members(before.Members), Members(after.Members))
            .AddLong("الملخص", before.Summary, after.Summary);

        public static string People(IEnumerable<SupervisionPersonDto> people) =>
            string.Join("، ", people.Select(p => p.Title == null ? p.Name : $"{p.Name} ({p.Title})"));

        private static string Members(IEnumerable<SupervisionCommitteeMemberDto> members) =>
            string.Join("، ", members.Select(m => $"{m.Name} ({m.RoleName}{(m.JobTitle == null ? string.Empty : $"، {m.JobTitle}")})"));
    }
}
