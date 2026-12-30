using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Dashboards
{
    /// <summary>العد التنازلي للمواعيد: ما يحين ضمن المدة، وما فات ولم يُعالج مهما قدُم (عدا مهل الإنذارات)</summary>
    public static class SupervisionDeadlineRules
    {
        /// <summary>لا يُسجَّل أن المقاول استجاب لإنذاره، فمهلة فاتت تبقى في القائمة هذه المدة وحدها</summary>
        public const int PassedWarningDays = 30;

        /// <summary>الأقرب (والأقدم فواتاً) أولاً</summary>
        public static List<SupervisionDeadlineDto> Build(IReadOnlyCollection<SupervisionTenderStageRow> tenders, IReadOnlyCollection<SupervisionCommitteeValidityRow> committees,
            IReadOnlyCollection<SupervisionHeldGuaranteeRow> guarantees, IReadOnlyCollection<SupervisionWarningDeadlineRow> warnings, DateTime now, int horizonDays)
        {
            // لجنة انتهت مدتها ولا عملية في فرعها قد تحتاجها: لا موعد فات
            var needing = tenders.Where(t => t.Status is >= SupervisionTenderStatus.Approved and <= SupervisionTenderStatus.FinancialOpening).Select(t => t.BranchId).ToHashSet();
            return tenders.SelectMany(t => Of(t, now))
                .Concat(committees.Where(c => c.ValidUntil.Date >= now.Date || needing.Contains(c.BranchId)).Select(c => Of(c, now)))
                .Concat(guarantees.Where(g => g.ExpiryDate != null && !IsReleasable(g)).Select(g => Of(g, now)))
                .Concat(warnings.Where(w => w.Deadline.Date >= now.Date.AddDays(-PassedWarningDays)).Select(w => Of(w, now)))
                .Where(d => d.DaysLeft <= horizonDays)
                .OrderBy(d => d.DueDate).ThenBy(d => d.Kind).ThenBy(d => d.EntityId)
                .ToList();
        }

        private static IEnumerable<SupervisionDeadlineDto> Of(SupervisionTenderStageRow t, DateTime now)
        {
            SupervisionDeadlineDto Due(SupervisionDeadlineKind kind, DateTime date) => New(kind, SupervisionEntityType.Tender, t.Id, t.Number, t.Title, t.BranchId, date, now,
                t.ProjectId, t.ProjectCode, t.ProjectName);

            if (t.Status == SupervisionTenderStatus.Receiving && t.ClosesAt is DateTime closes) yield return Due(SupervisionDeadlineKind.BidsOpening, closes);
            if (t.Status == SupervisionTenderStatus.ObjectionPeriod && t.ObjectionEndsOn is DateTime objection) yield return Due(SupervisionDeadlineKind.ObjectionEnd, objection);
            if (t.Status == SupervisionTenderStatus.Awarded && t.AwardDeadline is DateTime winner) yield return Due(SupervisionDeadlineKind.WinnerDeadline, winner);
            if (t.Status is >= SupervisionTenderStatus.DocumentsOpening and <= SupervisionTenderStatus.Awarded && t.OfferValidityDays > 0 && t.ClosesAt is DateTime closed)
                yield return Due(SupervisionDeadlineKind.OffersValidity, closed.Date.AddDays(t.OfferValidityDays));
        }

        private static SupervisionDeadlineDto Of(SupervisionCommitteeValidityRow c, DateTime now) =>
            New(SupervisionDeadlineKind.CommitteeValidity, SupervisionEntityType.Document, c.DocumentId, c.Number, SupervisionRules.Name(c.Kind), c.BranchId, c.ValidUntil, now);

        private static SupervisionDeadlineDto Of(SupervisionHeldGuaranteeRow g, DateTime now) =>
            New(SupervisionDeadlineKind.GuaranteeExpiry, SupervisionEntityType.Guarantee, g.Id, g.Number, SupervisionRules.GuaranteeLabel(g.Kind, g.Form, g.Number, g.ContractorName),
                g.BranchId, g.ExpiryDate!.Value, now, g.ProjectId, g.ProjectCode, g.ProjectName);

        private static SupervisionDeadlineDto Of(SupervisionWarningDeadlineRow w, DateTime now) =>
            New(SupervisionDeadlineKind.WarningEnd, SupervisionEntityType.Document, w.DocumentId, w.Number, $"إنذار {w.ContractorName}: {SupervisionRules.Name(w.Reason)}",
                w.BranchId, w.Deadline, now, w.ProjectId, w.ProjectCode, w.ProjectName);

        private static SupervisionDeadlineDto New(SupervisionDeadlineKind kind, SupervisionEntityType type, int id, string? number, string title, int branchId, DateTime due, DateTime now,
            int? projectId = null, string? projectCode = null, string? projectName = null)
        {
            var left = (due.Date - now.Date).Days;
            return new SupervisionDeadlineDto
            {
                Kind = (int)kind,
                KindName = SupervisionRules.Name(kind),
                EntityType = (int)type,
                EntityId = id,
                Number = number,
                Title = title,
                BranchId = branchId,
                ProjectId = projectId,
                ProjectCode = projectCode,
                ProjectName = projectName,
                DueDate = due,
                DaysLeft = left,
                // نهاية التقديم بساعتها، وبقية المواعيد حتى نهاية يومها
                IsOverdue = kind == SupervisionDeadlineKind.BidsOpening ? now >= due : left < 0
            };
        }

        // ════════════════════ التأمينات المحجوزة ════════════════════

        /// <summary>انتهت الحاجة إليها: عرضها خرج من المنافسة، أو عقدها استُلم نهائياً أو فُسخ أو أُلغي</summary>
        public static bool IsReleasable(SupervisionContractStatus? contractStatus, SupervisionTenderStatus? tenderStatus, SupervisionBidStatus? bidStatus) =>
            contractStatus is { } contract ? SupervisionRules.IsClosed(contract)
            : tenderStatus is { } tender && bidStatus is { } bid && !SupervisionTenderRules.StillCompeting(tender, bid);

        private static bool IsReleasable(SupervisionHeldGuaranteeRow g) => IsReleasable(g.ContractStatus, g.TenderStatus, g.BidStatus);

        public static List<SupervisionGuaranteeSummaryDto> Summary(IReadOnlyCollection<SupervisionHeldGuaranteeRow> guarantees, DateTime today, int horizonDays) =>
            guarantees.GroupBy(g => (g.Kind, g.Currency)).OrderBy(g => g.Key.Kind).ThenBy(g => g.Key.Currency).Select(group =>
            {
                var needed = group.Where(g => !IsReleasable(g)).ToList();
                var expired = needed.Where(g => g.ExpiryDate?.Date < today.Date).ToList();
                var expiring = needed.Where(g => g.ExpiryDate?.Date >= today.Date && g.ExpiryDate.Value.Date <= today.Date.AddDays(horizonDays)).ToList();
                var releasable = group.Where(IsReleasable).ToList();
                return new SupervisionGuaranteeSummaryDto
                {
                    Kind = (int)group.Key.Kind,
                    KindName = SupervisionRules.Name(group.Key.Kind),
                    Currency = (int)group.Key.Currency,
                    CurrencyName = SupervisionRules.Name(group.Key.Currency),
                    HeldCount = group.Count(),
                    HeldAmount = group.Sum(g => g.Amount),
                    ExpiringCount = expiring.Count,
                    ExpiringAmount = expiring.Sum(g => g.Amount),
                    ExpiredCount = expired.Count,
                    ExpiredAmount = expired.Sum(g => g.Amount),
                    ReleasableCount = releasable.Count,
                    ReleasableAmount = releasable.Sum(g => g.Amount)
                };
            }).ToList();
    }
}
