using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.FollowUp
{
    /// <summary>حساب متابعة التنفيذ: مدة العقد وتأخيره وإنجازه، ومتوسط المشروع من عقوده. وكل جزء لمن يملك عرض مصدره</summary>
    public static class SupervisionFollowUpRules
    {
        public static SupervisionContractFollowUpDto Contract(SupervisionContractFollowUpRow row, Viewer viewer, DateTime today)
        {
            var dto = new SupervisionContractFollowUpDto { DelayDays = DelayDays(row, today) };
            if (IsTimed(row.Status)) dto.ElapsedPercent = SupervisionRules.ElapsedPercent(row.CommencementDate, row.DurationDays, row.ActualEndDate ?? today);
            if (row.Status == SupervisionContractStatus.Running && SupervisionRules.PlannedEnd(row.CommencementDate, row.DurationDays) is DateTime end && end >= today.Date)
                dto.DaysLeft = (end - today.Date).Days;

            var (seesQuantities, seesVisits) = (viewer.Has(SupervisionPermissions.ViewQuantities), viewer.Has(SupervisionPermissions.ViewVisits));
            if (seesQuantities && row.Measured is { } measured)
                (dto.MeasuredPercent, dto.MeasuredAt, dto.ExecutedValue) = (measured.Percent, measured.At, measured.ExecutedValue);
            if (Estimated(row, seesQuantities, seesVisits) is { } estimated)
                (dto.EstimatedPercent, dto.EstimatedAt) = (estimated.Percent, estimated.At);
            dto.ProgressIsMeasured = dto.MeasuredPercent != null;
            dto.ProgressPercent = dto.MeasuredPercent ?? dto.EstimatedPercent;

            if (!seesVisits) return dto;
            dto.LastVisitAt = row.LastVisitAt;
            dto.NextVisitAt = NextVisit(row);
            dto.VisitsAwaitingResults = row.VisitsAwaitingResults;
            dto.OpenFindings = row.OpenFindings;
            dto.OverdueFindings = row.OverdueFindings;
            dto.UrgentFindings = row.UrgentFindings;
            return dto;
        }

        /// <param name="rows">كل عقود المشروع</param>
        public static SupervisionProjectFollowUpDto Project(IEnumerable<SupervisionContractFollowUpRow> rows, Viewer viewer, DateTime today)
        {
            var followed = rows.Where(r => SupervisionDocumentRules.IsSigned(r.Status) && SupervisionRules.CountsAsContracted(r.Status))
                .Select(r => (Row: r, FollowUp: Contract(r, viewer, today))).ToList();
            var delays = followed.Where(c => c.Row.Status == SupervisionContractStatus.Running && c.FollowUp.DelayDays > 0).Select(c => c.FollowUp.DelayDays).ToList();
            var dto = new SupervisionProjectFollowUpDto
            {
                ProgressPercent = Average(followed),
                DelayedContracts = delays.Count,
                DelayDays = delays.DefaultIfEmpty(0).Max()
            };
            dto.ProgressIsMeasured = dto.ProgressPercent != null && followed.All(c => c.FollowUp.ProgressIsMeasured);
            if (!viewer.Has(SupervisionPermissions.ViewVisits)) return dto;
            dto.LastVisitAt = followed.Max(c => c.FollowUp.LastVisitAt);
            dto.NextVisitAt = followed.Min(c => c.FollowUp.NextVisitAt);
            dto.VisitsAwaitingResults = followed.Sum(c => c.Row.VisitsAwaitingResults);
            dto.OpenFindings = followed.Sum(c => c.Row.OpenFindings);
            dto.OverdueFindings = followed.Sum(c => c.Row.OverdueFindings);
            dto.UrgentFindings = followed.Sum(c => c.Row.UrgentFindings);
            return dto;
        }

        // ════════════════════ المدة ════════════════════

        /// <summary>المدة تجري أو توقفت بالانتهاء الفعلي؛ والمفسوخ لا تاريخ انتهاء له فلا تُحسب مدته</summary>
        private static bool IsTimed(SupervisionContractStatus status) =>
            status is SupervisionContractStatus.Running or SupervisionContractStatus.WorksEnded
                or SupervisionContractStatus.ProvisionallyAccepted or SupervisionContractStatus.FinallyAccepted;

        private static int DelayDays(SupervisionContractFollowUpRow row, DateTime today) =>
            IsTimed(row.Status) && SupervisionRules.PlannedEnd(row.CommencementDate, row.DurationDays) is DateTime end
                ? Math.Max(0, ((row.ActualEndDate ?? today).Date - end).Days)
                : 0;

        // ════════════════════ الإنجاز ════════════════════

        /// <summary>الأحدث من مصادر التقدير التي يراها المستخدم؛ وفي اليوم نفسه يُقدَّم كتاب الانتهاء ثم المحضر</summary>
        private static SupervisionProgressPoint? Estimated(SupervisionContractFollowUpRow row, bool seesQuantities, bool seesVisits)
        {
            SupervisionProgressPoint?[] points =
            [
                row.ActualEndDate is DateTime end ? new(100, end) : null,
                seesQuantities ? row.Written : null,
                seesVisits ? row.Visited : null
            ];
            return points.OfType<SupervisionProgressPoint>().OrderByDescending(p => p.At.Date).FirstOrDefault();
        }

        /// <summary>متوسط مرجَّح بقيم العقود، بعملة واحدة أو بأسعار صرفها المكتوبة</summary>
        private static decimal? Average(IReadOnlyCollection<(SupervisionContractFollowUpRow Row, SupervisionContractFollowUpDto FollowUp)> contracts)
        {
            if (contracts.All(c => c.FollowUp.ProgressPercent == null)) return null;
            var mixed = contracts.Select(c => c.Row.Currency).Distinct().Count() > 1;
            var weights = contracts.Select(c => (c.FollowUp.ProgressPercent, Weight: Weight(c.Row, mixed))).ToList();
            var total = weights.Sum(w => w.Weight);
            return total is > 0 && weights.All(w => w.Weight != null)
                ? Math.Round(weights.Sum(w => (w.ProgressPercent ?? 0) * w.Weight!.Value) / total.Value, 2, MidpointRounding.AwayFromZero)
                : null;
        }

        private static decimal? Weight(SupervisionContractFollowUpRow row, bool mixed) =>
            mixed && row.Currency == SupervisionCurrency.Usd ? row.Value * row.UsdToSypRate : row.Value;

        // ════════════════════ الزيارات ════════════════════

        private static DateTime? NextVisit(SupervisionContractFollowUpRow row) =>
            SupervisionRules.IsClosed(row.Status) ? null : row.PlannedVisitAt ?? row.NextVisitDate;
    }
}
