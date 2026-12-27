using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.QualityReports
{
    /// <summary>المراجع التي تحقّقت منها لجنة الجودة: قائمة في النموذج، ورقم واحد في القاعدة</summary>
    public static class SupervisionQualityReportRules
    {
        private static readonly SupervisionCheckedReferences[] All =
            Enum.GetValues<SupervisionCheckedReferences>().Where(r => r != SupervisionCheckedReferences.None).ToArray();

        public static bool AreReferences(IReadOnlyCollection<int>? values) =>
            values == null || values.All(v => All.Contains((SupervisionCheckedReferences)v));

        public static SupervisionCheckedReferences Combine(IEnumerable<int>? values) =>
            (values ?? []).Aggregate(SupervisionCheckedReferences.None, (all, v) => all | (SupervisionCheckedReferences)v);

        public static List<int> List(SupervisionCheckedReferences references) =>
            All.Where(r => references.HasFlag(r)).Select(r => (int)r).ToList();

        public static string Names(IEnumerable<int> references) =>
            string.Join("، ", references.Select(r => SupervisionRules.Name((SupervisionCheckedReferences)r)));
    }
}
