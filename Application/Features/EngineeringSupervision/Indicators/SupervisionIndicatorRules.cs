using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Changes;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Indicators
{
    /// <summary>
    /// حساب مؤشرات دليل قسم التعاقد. كل مؤشر بتاريخ وقوعه على الورق (بداية التقديم، تاريخ كتاب الترسية، تاريخ العقد…)، والفشل والإلغاء
    /// والفسخ بتاريخ تسجيلها. المبالغ لكل عملة وحدها، والمتوسطات بالأيام التقويمية.
    /// </summary>
    public static class SupervisionIndicatorRules
    {
        public const string Count = "count", Amount = "amount", Percent = "percent", Days = "days";

        private const int MaxSpecialties = 10;

        public static List<SupervisionIndicatorSectionDto> Build(SupervisionIndicatorData data) =>
        [
            new() { Key = "tenders", Title = "الطرح والعروض", Indicators = Tenders(data) },
            new() { Key = "contracts", Title = "العقود", Indicators = Contracts(data) },
            new() { Key = "changes", Title = "أوامر التغيير وملاحق العقود", Indicators = Changes(data) },
            new() { Key = "contractors", Title = "المقاولون والتأمينات", Indicators = Contractors(data) },
            new() { Key = "documents", Title = "الوثائق والتظلمات", Indicators = Documents(data) },
            new() { Key = "performance", Title = "الأداء", Indicators = Performance(data) }
        ];

        // ════════════════════ الطرح والعروض ════════════════════

        private static List<SupervisionIndicatorDto> Tenders(SupervisionIndicatorData d)
        {
            var closed = d.Tenders.Where(t => t.Status is SupervisionTenderStatus.Failed or SupervisionTenderStatus.Cancelled).ToList();
            return
            [
                Counted(d, "announced", "عمليات أُعلن عنها", d.Tenders, t => t.OpensAt, t => SupervisionRules.Name(t.Path)),
                Counted(d, "bidsReceived", "عروض مستلمة", d.Bids, b => b.ReceivedAt, b => SupervisionRules.Name(b.Status)),
                Counted(d, "bidsQualified", "عروض قُبلت وثائقها", d.Bids.Where(b => b.HasDocsScore && b.Status != SupervisionBidStatus.Excluded), b => b.ReceivedAt, better: true),
                Counted(d, "bidsExcluded", "عروض استُبعدت بالوثائق", d.Bids.Where(b => b.Status == SupervisionBidStatus.Excluded), b => b.ReceivedAt, better: false),
                Counted(d, "bidsTechnicallyPassed", "عروض ناجحة فنياً", d.Bids.Where(b => b.HasTechnicalScore && b.Status != SupervisionBidStatus.TechnicallyFailed), b => b.ReceivedAt, better: true),
                Counted(d, "bidsTechnicallyFailed", "عروض راسبة فنياً", d.Bids.Where(b => b.Status == SupervisionBidStatus.TechnicallyFailed), b => b.ReceivedAt, better: false),
                Counted(d, "awarded", "عمليات أُرسيت", d.Awards, a => a.AwardedAt, better: true),
                Counted(d, "failed", "عمليات فشلت", closed.Where(t => t.Status == SupervisionTenderStatus.Failed), t => t.StatusSince, Cause, better: false),
                Counted(d, "cancelled", "عمليات أُلغيت", closed.Where(t => t.Status == SupervisionTenderStatus.Cancelled), t => t.StatusSince, Cause, better: false),
                Counted(d, "retendered", "عمليات أُعيد طرحها", d.Tenders.Where(t => t.PreviousPath != null), t => t.CreatedAt,
                    t => t.PreviousPath == t.Path ? "بالمسار نفسه" : $"إلى «{SupervisionRules.Name(t.Path)}»")
            ];
        }

        private static string Cause(SupervisionTenderIndicatorRow tender) => SupervisionRules.Name(tender.Cause ?? SupervisionTenderClosingCause.Other);

        // ════════════════════ العقود ════════════════════

        private static List<SupervisionIndicatorDto> Contracts(SupervisionIndicatorData d)
        {
            // ما أُلغي قبل مباشرته لا يُعدّ موقّعاً
            var signed = d.Contracts.Where(c => c.Status != SupervisionContractStatus.Cancelled).ToList();
            return
            [
                Counted(d, "signed", "عقود وُقّعت", signed, c => c.ContractDate, c => SupervisionRules.Name(c.Status), better: true),
                Counted(d, "certified", "عقود صُدّقت", signed, c => c.CertifiedDate, better: true),
                Counted(d, "commenced", "عقود بُوشرت", signed, c => c.CommencementDate, better: true),
                .. Amounts(d, "signedValue", "قيمة العقود الموقّعة", signed, c => c.ContractDate, c => c.Currency, c => c.Value),
                .. Amounts(d, "currentValue", "قيمتها الآن بعد أوامر التغيير", signed, c => c.ContractDate, c => c.Currency, c => c.CurrentValue),
                .. d.WithEstimates ? Saving(d, "Estimate", "الكلفة التقديرية", signed, c => c.Estimate) : [],
                .. d.WithSecrets ? Saving(d, "Secret", "السعر السري", signed, c => c.Secret) : [],
                Counted(d, "contractsCancelled", "عقود أُلغيت قبل المباشرة", d.Contracts.Where(c => c.Status == SupervisionContractStatus.Cancelled), c => c.StatusSince, better: false),
                Counted(d, "terminated", "عقود فُسخت", d.Contracts.Where(c => c.Status == SupervisionContractStatus.Terminated), c => c.StatusSince, better: false)
            ];
        }

        /// <summary>التوفير = المرجع − قيمة العقد، للعقود الموقّعة التي لعمليتها مرجع بعملتها؛ والسالب تجاوز</summary>
        private static List<SupervisionIndicatorDto> Saving(SupervisionIndicatorData d, string key, string reference, List<SupervisionContractIndicatorRow> signed,
            Func<SupervisionContractIndicatorRow, decimal?> of)
        {
            var known = signed.Where(c => of(c) != null).ToList();
            var amounts = Amounts(d, $"saving{key}", $"التوفير عن {reference}", known, c => c.ContractDate, c => c.Currency, c => of(c)!.Value - c.Value, better: true);
            foreach (var currency in Currencies(d, known, c => c.ContractDate, c => c.Currency))
                amounts.Add(Of($"saving{key}Percent", $"نسبة التوفير عن {reference}", Percent, Rate(d.Period), Rate(d.Previous), better: true, currency: currency));
            return amounts;

            decimal? Rate(SupervisionPeriod period)
            {
                var rows = known.Where(c => period.Contains(c.ContractDate)).ToList();
                var total = rows.Sum(c => of(c)!.Value);
                return total == 0 ? null : Round((total - rows.Sum(c => c.Value)) * 100 / total);
            }
        }

        // ════════════════════ أوامر التغيير والملاحق ════════════════════

        private static List<SupervisionIndicatorDto> Changes(SupervisionIndicatorData d)
        {
            var annexes = d.Documents.Where(r => r.Kind == SupervisionDocumentKind.ContractAnnex).ToList();
            var limits = d.ChangedContracts.Select(c => SupervisionChangeRules.Limit(c.Value, c.LimitPercent, c.Increases, c.Decreases)).ToList();
            var (near, over) = (limits.Count(l => l.IsNear), limits.Count(l => l.IsOver));
            return
            [
                Counted(d, "changeOrders", "أوامر تغيير اعتُمدت", d.Changes, c => c.Date, Requester),
                .. Amounts(d, "changesIncrease", "زيادات أوامر التغيير", d.Changes.Where(c => c.Value > 0).ToList(), c => c.Date, c => c.Currency, c => c.Value, by: Requester),
                .. Amounts(d, "changesDecrease", "نواقص أوامر التغيير", d.Changes.Where(c => c.Value < 0).ToList(), c => c.Date, c => c.Currency, c => -c.Value, by: Requester),
                Summed(d, "changesExtension", "أيام مُدّدت بها العقود", d.Changes, c => c.ExtensionDays),
                Summed(d, "changesJustified", "أيام تأخير مبررة", d.Changes, c => c.JustifiedDays),
                Of("annexes", "ملاحق عقود اعتُمدت", Count, annexes.Where(r => r.IsCurrent).Sum(r => r.Count), annexes.Where(r => !r.IsCurrent).Sum(r => r.Count)),
                Now("changesNearLimit", "عقود قائمة اقتربت من حد أوامر التغيير أو تجاوزته", near + over, [("اقتربت من الحد", near), ("تجاوزته بقرار استثنائي", over)], better: false)
            ];
        }

        private static string Requester(SupervisionChangeIndicatorRow change) => SupervisionRules.Name(change.RequestedBy);

        /// <summary>مجموع أيام، وتوزعه على جهات الطلب</summary>
        private static SupervisionIndicatorDto Summed(SupervisionIndicatorData d, string key, string label, IReadOnlyList<SupervisionChangeIndicatorRow> rows, Func<SupervisionChangeIndicatorRow, int> days)
        {
            var changed = rows.Where(r => days(r) != 0).ToList();
            decimal Sum(IEnumerable<SupervisionChangeIndicatorRow> of, SupervisionPeriod period) => of.Where(r => period.Contains(r.Date)).Sum(days);
            return Of(key, label, Count, Sum(changed, d.Period), Sum(changed, d.Previous), items: changed.GroupBy(r => r.RequestedBy).OrderBy(g => g.Key)
                .Select(g => new SupervisionIndicatorItemDto(SupervisionRules.Name(g.Key), Sum(g, d.Period), Sum(g, d.Previous))));
        }

        // ════════════════════ المقاولون والتأمينات ════════════════════

        private static List<SupervisionIndicatorDto> Contractors(SupervisionIndicatorData d)
        {
            List<SupervisionIndicatorDto> list = [];
            if (d.Contractors is { } registry)
            {
                list.Add(Now("contractors", "مقاولون في السجل", registry.Sum(c => c.Count), registry.GroupBy(c => c.Status).OrderBy(g => g.Key).Select(g => (SupervisionRules.Name(g.Key), g.Sum(c => c.Count)))));
                var specialties = registry.Where(c => c.Specialty != null).GroupBy(c => c.Specialty!.Trim()).Select(g => (Name: g.Key, Count: g.Sum(c => c.Count)))
                    .OrderByDescending(s => s.Count).ThenBy(s => s.Name, StringComparer.CurrentCulture).ToList();
                var shown = specialties.Take(MaxSpecialties).ToList();
                if (specialties.Count > MaxSpecialties) shown.Add(("اختصاصات أخرى", specialties.Skip(MaxSpecialties).Sum(s => s.Count)));
                list.Add(Now("contractorsBySpecialty", "مقاولون باختصاص مسجّل", specialties.Sum(s => s.Count), shown));
                list.Add(Counted(d, "contractorsNew", "مقاولون سُجّلوا", d.NewContractors, c => c));
            }

            var signed = d.Contracts.Where(c => c.Status != SupervisionContractStatus.Cancelled).ToList();
            int Contracted(SupervisionPeriod period) => signed.Where(c => period.Contains(c.ContractDate)).Select(c => c.ContractorId).Distinct().Count();
            list.Add(Of("contractorsContracted", "مقاولون وُقّعت معهم عقود", Count, Contracted(d.Period), Contracted(d.Previous)));
            list.Add(Counted(d, "penalties", "كتب غرامات تأخير", d.Penalties, p => p.Date, better: false));
            list.AddRange(Amounts(d, "penaltiesAmount", "مبالغ الغرامات", d.Penalties, p => p.Date, p => p.Currency, p => p.Amount, better: false));
            list.Add(Counted(d, "warnings", "إنذارات وُجّهت إلى مقاولين", d.Warnings, w => w.Date, w => SupervisionRules.Name(w.Reason), better: false));

            foreach (var group in d.HeldGuarantees.GroupBy(g => g.Currency).OrderBy(g => g.Key))
                list.Add(Now("guaranteesHeldAmount", "تأمينات محجوزة", group.Sum(g => g.Amount), group.OrderBy(g => g.Kind).Select(g => ($"{SupervisionRules.Name(g.Kind)} ({g.Count})", g.Amount)),
                    Amount, group.Key));
            list.Add(Now("guaranteesHeld", "عدد التأمينات المحجوزة", d.HeldGuarantees.Sum(g => g.Count),
                d.HeldGuarantees.GroupBy(g => g.Kind).OrderBy(g => g.Key).Select(g => (SupervisionRules.Name(g.Key), g.Sum(x => x.Count)))));
            list.Add(Now("guaranteesExpiring", "تأمينات محجوزة انتهت أو قاربت", d.HeldGuarantees.Sum(g => g.Expiring),
                d.HeldGuarantees.GroupBy(g => g.Kind).OrderBy(g => g.Key).Select(g => (SupervisionRules.Name(g.Key), g.Sum(x => x.Expiring))), better: false));
            foreach (var (status, key, label) in new[]
                     { (SupervisionGuaranteeStatus.Released, "guaranteesReleased", "تأمينات أُفرج عنها"), (SupervisionGuaranteeStatus.Forfeited, "guaranteesForfeited", "تأمينات صودرت") })
            {
                var rows = d.GuaranteeDecisions.Where(g => g.Status == status).ToList();
                list.Add(Counted(d, key, label, rows, g => g.DecisionDate));
                list.AddRange(Amounts(d, $"{key}Amount", $"مبالغ {label}", rows, g => g.DecisionDate, g => g.Currency, g => g.Amount));
            }
            return list;
        }

        // ════════════════════ الوثائق والتظلمات ════════════════════

        private static readonly SupervisionDocumentKind[] Committees =
        [
            SupervisionDocumentKind.TechnicalOpeningCommittee, SupervisionDocumentKind.FinancialOpeningCommittee,
            SupervisionDocumentKind.ProvisionalCommittee, SupervisionDocumentKind.FinalCommittee
        ];

        private static readonly SupervisionDocumentKind[] TenderPapers = [SupervisionDocumentKind.TenderSession, SupervisionDocumentKind.TenderAward, SupervisionDocumentKind.AwardNotice];

        private static List<SupervisionIndicatorDto> Documents(SupervisionIndicatorData d) =>
        [
            ByKind(d, "documentsIssued", "وثائق صدرت عن الإدارة", r => r.Source == SupervisionDocumentSource.Administration),
            ByKind(d, "documentsReceived", "وثائق وردت من الفروع التنفيذية", r => r.Source == SupervisionDocumentSource.ExecutingBranch),
            ByKind(d, "committees", "لجان شُكّلت", r => Committees.Contains(r.Kind)),
            ByKind(d, "tenderPapers", "محاضر فض وكتب ترسية وإخطارات", r => TenderPapers.Contains(r.Kind)),
            Counted(d, "complaintsFiled", "تظلمات قُدّمت", d.Complaints, c => c.FiledAt, better: false),
            Counted(d, "complaintsDecided", "تظلمات بُتّ فيها", d.Complaints.Where(c => c.Decision != SupervisionComplaintDecision.Pending), c => c.DecidedAt, c => SupervisionRules.Name(c.Decision)),
            Now("complaintsPending", "تظلمات قيد الدراسة", d.Complaints.Count(c => c.Decision == SupervisionComplaintDecision.Pending), [], better: false)
        ];

        private static SupervisionIndicatorDto ByKind(SupervisionIndicatorData d, string key, string label, Func<SupervisionDocumentCountRow, bool> where)
        {
            var rows = d.Documents.Where(where).ToList();
            int Total(IEnumerable<SupervisionDocumentCountRow> of, bool current) => of.Where(r => r.IsCurrent == current).Sum(r => r.Count);
            return Of(key, label, Count, Total(rows, true), Total(rows, false), items: rows.GroupBy(r => r.Kind).OrderBy(g => g.Key)
                .Select(g => new SupervisionIndicatorItemDto(SupervisionRules.Name(g.Key), Total(g, true), Total(g, false))));
        }

        // ════════════════════ الأداء ════════════════════

        private static List<SupervisionIndicatorDto> Performance(SupervisionIndicatorData d)
        {
            var signed = d.Contracts.Where(c => c.Status != SupervisionContractStatus.Cancelled).ToList();
            List<SupervisionIndicatorDto> list =
            [
                Average(d, "daysToAnnounce", "من الطلب إلى الإعلان", d.Tenders, t => t.OpensAt, t => t.CreatedAt),
                Average(d, "daysToAward", "من نهاية التقديم إلى الترسية", d.Awards, a => a.AwardedAt, a => a.ClosedAt),
                Average(d, "daysToSign", "من الترسية إلى توقيع العقد", signed, c => c.ContractDate, c => c.AwardedAt),
                Average(d, "daysToCertify", "من التوقيع إلى التصديق", signed, c => c.CertifiedDate, c => c.ContractDate),
                Average(d, "daysToCommence", "من التصديق إلى المباشرة", signed, c => c.CommencementDate, c => c.CertifiedDate),
                Average(d, "daysTotal", "الدورة كاملة: من الطلب إلى توقيع العقد", signed, c => c.ContractDate, c => c.RequestedAt),
                Of("returnedRate", "وثائق أُعيدت للاستكمال من المرسلة للتوقيع", Percent, Rate(d.Returns), Rate(d.PreviousReturns), better: false,
                    items: [new("أُرسلت للتوقيع", d.Returns.Submitted, d.PreviousReturns.Submitted), new("رُفضت وعادت", d.Returns.Returned, d.PreviousReturns.Returned)])
            ];
            if (d.Late is { } late)
                list.Add(Now("stalled", "معاملات متعثرة", late.Count, late.GroupBy(w => w.Step).OrderBy(g => g.Key).Select(g => (SupervisionRules.Name(g.Key), g.Count())), better: false));
            return list;

            static decimal? Rate(SupervisionReturnsRow r) => r.Submitted == 0 ? null : Round(r.Returned * 100m / r.Submitted);
        }

        /// <summary>متوسط الأيام بين تاريخين لما انتهت خطوته في الفترة؛ ما سُجّل بعد وقوعه (بداية بعد النهاية) يُحسب صفراً</summary>
        private static SupervisionIndicatorDto Average<T>(SupervisionIndicatorData d, string key, string label, IReadOnlyList<T> rows, Func<T, DateTime?> end, Func<T, DateTime?> start)
        {
            decimal? Of(SupervisionPeriod period)
            {
                var days = rows.Where(r => period.Contains(end(r)) && start(r) != null).Select(r => Math.Max(0, (end(r)!.Value.Date - start(r)!.Value.Date).Days)).ToList();
                return days.Count == 0 ? null : Round((decimal)days.Average());
            }
            return SupervisionIndicatorRules.Of(key, label, Days, Of(d.Period), Of(d.Previous), better: false);
        }

        // ════════════════════ البناء ════════════════════

        /// <summary>عدد ما وقع في الفترة، وتوزعه إن طُلب (الأكثر أولاً)</summary>
        private static SupervisionIndicatorDto Counted<T>(SupervisionIndicatorData d, string key, string label, IEnumerable<T> rows, Func<T, DateTime?> date,
            Func<T, string>? by = null, bool? better = null)
        {
            var (now, before) = (rows.Where(r => d.Period.Contains(date(r))).ToList(), rows.Where(r => d.Previous.Contains(date(r))).ToList());
            IEnumerable<SupervisionIndicatorItemDto>? items = null;
            if (by != null)
            {
                var (current, previous) = (now.CountBy(by).ToDictionary(), before.CountBy(by).ToDictionary());
                items = current.Keys.Union(previous.Keys).Select(k => new SupervisionIndicatorItemDto(k, current.GetValueOrDefault(k), previous.GetValueOrDefault(k)))
                    .OrderByDescending(i => i.Value).ThenByDescending(i => i.Previous);
            }
            return Of(key, label, Count, now.Count, before.Count, better, items: items);
        }

        /// <summary>مجموع المبالغ: مؤشر لكل عملة وردت في الفترتين، وتوزعه إن طُلب (الأكبر أولاً)</summary>
        private static List<SupervisionIndicatorDto> Amounts<T>(SupervisionIndicatorData d, string key, string label, IReadOnlyList<T> rows, Func<T, DateTime?> date,
            Func<T, SupervisionCurrency> currency, Func<T, decimal> amount, bool? better = null, Func<T, string>? by = null) =>
            Currencies(d, rows, date, currency).Select(c =>
            {
                var own = rows.Where(r => currency(r) == c).ToList();
                decimal Sum(IEnumerable<T> of, SupervisionPeriod period) => of.Where(r => period.Contains(date(r))).Sum(amount);
                var items = by == null ? null : own.GroupBy(by).Select(g => new SupervisionIndicatorItemDto(g.Key, Sum(g, d.Period), Sum(g, d.Previous)))
                    .OrderByDescending(i => i.Value).ThenByDescending(i => i.Previous);
                return Of(key, label, Amount, Sum(own, d.Period), Sum(own, d.Previous), better, currency: c, items: items);
            }).ToList();

        private static List<SupervisionCurrency> Currencies<T>(SupervisionIndicatorData d, IEnumerable<T> rows, Func<T, DateTime?> date, Func<T, SupervisionCurrency> currency) =>
            rows.Where(r => d.Period.Contains(date(r)) || d.Previous.Contains(date(r))).Select(currency).Distinct().Order().ToList();

        private static SupervisionIndicatorDto Now(string key, string label, int value, IEnumerable<(string Label, int Value)> items, bool? better = null) =>
            Now(key, label, value, items.Select(i => (i.Label, (decimal)i.Value)), Count, null, better);

        private static SupervisionIndicatorDto Now(string key, string label, decimal value, IEnumerable<(string Label, decimal Value)> items, string unit, SupervisionCurrency? currency, bool? better = null)
        {
            var dto = Of(key, label, unit, value, null, better, currency, items.Select(i => new SupervisionIndicatorItemDto(i.Label, i.Value, null)));
            dto.IsSnapshot = true;
            return dto;
        }

        private static SupervisionIndicatorDto Of(string key, string label, string unit, decimal? value, decimal? previous, bool? better = null, SupervisionCurrency? currency = null,
            IEnumerable<SupervisionIndicatorItemDto>? items = null) => new()
            {
                Key = key,
                Label = label,
                Unit = unit,
                Currency = (int?)currency,
                CurrencyName = currency is { } c ? SupervisionRules.Name(c) : null,
                Value = value,
                Previous = previous,
                ChangePercent = Change(value, previous),
                HigherIsBetter = better,
                Items = items?.ToList() ?? []
            };

        /// <summary>التغيّر عن الفترة السابقة %، بمنزلة عشرية؛ null إن كانت صفراً أو لا بيانات</summary>
        public static decimal? Change(decimal? value, decimal? previous) =>
            value is decimal now && previous is decimal before && before != 0 ? Round((now - before) * 100 / Math.Abs(before)) : null;

        private static decimal Round(decimal value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);
    }
}
