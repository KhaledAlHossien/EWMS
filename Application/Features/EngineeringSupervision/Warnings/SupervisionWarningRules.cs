using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Penalties;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Warnings
{
    /// <summary>متى يُقترح إنذار المقاول. الاقتراح من أرقام العقد وحدها، والقرار لمن يملك إضافته</summary>
    public static class SupervisionWarningRules
    {
        /// <summary>غرامة عقد جارٍ بلغت سقفها، وكفالة محجوزة انتهت ولم تُمدَّد؛ ولا اقتراح ما دام إنذار بالمخالفة نفسها يُعدّ أو في مهلته</summary>
        public static List<SupervisionWarningSuggestionDto> Suggest(SupervisionContractDto contract, IReadOnlyCollection<string> expiredGuarantees,
            IReadOnlyCollection<SupervisionContractWarningRow> warnings, DateTime today)
        {
            List<SupervisionWarningSuggestionDto> suggestions = [];
            if (contract.Status == (int)SupervisionContractStatus.Running && contract.PlannedEndDate is DateTime end
                && SupervisionPenaltyRules.ReachedCap(end, today, contract.JustifiedDays, contract.Terms.DailyPenaltyPercent, contract.Terms.PenaltyDoublesEveryDays, contract.Terms.PenaltyCapPercent))
                Add(SupervisionWarningReason.ExecutionDelay,
                    $"بلغت غرامة التأخير سقفها ({SupervisionChanges.Number(contract.Terms.PenaltyCapPercent)}%) والأعمال جارية بعد الإنجاز التعاقدي {end:yyyy/MM/dd}");
            if (expiredGuarantees.Count > 0) Add(SupervisionWarningReason.GuaranteeExtension, $"كفالات محجوزة انتهت ولم تُمدَّد: {string.Join("، ", expiredGuarantees)}");
            return suggestions;

            void Add(SupervisionWarningReason reason, string why)
            {
                var same = warnings.Where(w => w.Reason == reason).ToList();
                if (same.Any(w => w.Status != SupervisionDocumentStatus.Archived || w.Deadline.Date >= today.Date)) return;
                if (same.Count > 0) why += $". وانتهت مهلة الإنذار {same[^1].Number} ({same[^1].Deadline:yyyy/MM/dd}) — يُنظر في إنذار ثانٍ أو في فسخ العقد";
                suggestions.Add(new((int)reason, SupervisionRules.Name(reason), why));
            }
        }

        public static SupervisionContractorWarningsDto? Summary(IReadOnlyCollection<SupervisionContractorWarningRow> rows)
        {
            if (rows.Count == 0) return null;
            var last = rows.MaxBy(r => (r.DocumentDate, r.DocumentId))!;
            return new SupervisionContractorWarningsDto
            {
                Count = rows.Count,
                LastDate = last.DocumentDate,
                LastReasonName = SupervisionRules.Name(last.Reason),
                Reasons = rows.GroupBy(r => r.Reason).OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                    .Select(g => new SupervisionWarningReasonCountDto((int)g.Key, SupervisionRules.Name(g.Key), g.Count())).ToList()
            };
        }
    }
}
