using Application.Features.EngineeringSupervision.Acceptances;
using Application.Features.EngineeringSupervision.Approvals;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// دورة الوثيقة. الورقية (الواردة من الفرع التنفيذي وورق الأرشيف): مسودة ثم مؤرشفة بصورتها الموقّعة، ولا تُرفض ورقة حدثت في
    /// الواقع لأن تواريخها غريبة بل يُنبَّه عليها. والإلكترونية (وثائق الإدارة): مسودة ثم بانتظار التواقيع ثم مؤرشفة أو مرفوضة،
    /// ويمنعها ما لم يحن وقته.
    /// </summary>
    public static partial class SupervisionDocumentRules
    {
        private const string NotCommenced = "لم تُسجَّل مباشرة هذا العقد — أرشف أمر المباشرة أولاً";
        private const string NotEnded = "لم تنتهِ أعمال العقد — أرشف كتاب انتهاء الأعمال أولاً";

        /// <summary>المسودة والمرفوضة تُعدَّلان وتُحذفان وتُرسلان للتوقيع</summary>
        public static bool IsEditable(SupervisionDocumentStatus status) => status is SupervisionDocumentStatus.Draft or SupervisionDocumentStatus.Rejected;

        /// <summary>سارية: مؤرشفة أو في طريقها إلى ذلك (يُبنى عليها غيرها)</summary>
        public static bool IsLive(SupervisionDocumentStatus status) =>
            status is SupervisionDocumentStatus.PendingSignatures or SupervisionDocumentStatus.Archived;

        // ════════════════════ مرحلة العقد ════════════════════

        /// <summary>ما يُضاف ولو استُلم العقد نهائياً: التقييم وتسليم الاستثمار وورق الأرشيف (ورقة متأخرة)</summary>
        public static bool OutlivesContract(SupervisionDocumentKind kind) =>
            NeedsSummary(kind) || kind is SupervisionDocumentKind.ContractorEvaluation or SupervisionDocumentKind.InvestmentHandover;

        /// <summary>ما يمنع إضافة وثيقة إلى العقد في مرحلته (null = لا مانع)</summary>
        public static string? CreateProblem(SupervisionDocumentKind kind, SupervisionContractStatus contract, DateTime? commencement, DateTime? ended)
        {
            if (SupervisionSigningRules.IsElectronic(kind)) return StageProblem(kind, contract, commencement, ended);
            if (NeedsContract(kind) && !IsSigned(contract)) return $"العقد {SupervisionRules.Name(contract)} — الوثائق الميدانية لعقد موقّع";
            if (contract == SupervisionContractStatus.Cancelled) return "العقد المختار ملغى";
            return contract == SupervisionContractStatus.FinallyAccepted && !OutlivesContract(kind)
                ? "العقد مستلم نهائياً — الورقة المتأخرة تُضاف «كتاباً أو وثيقة أخرى»" : null;
        }

        /// <summary>
        /// ما يمنع وثيقة إلكترونية في مرحلة العقد (null = لا مانع): قاعدة واحدة للإضافة والإرسال للتوقيع والأرشفة. وما ليس منها
        /// ورق لا تمنعه المرحلة.
        /// </summary>
        public static string? StageProblem(SupervisionDocumentKind kind, SupervisionContractStatus contract, DateTime? commencement, DateTime? ended)
        {
            var closed = $"العقد {SupervisionRules.Name(contract)}";
            if (contract == SupervisionContractStatus.Cancelled) return closed;
            switch (kind)
            {
                // قبل المباشرة يُعاد العقد إلى الإعداد ويُعدَّل. والمفسوخ لا يُغيَّر، لكن أيامه المبررة تدخل في تصفية غرامته (SupervisionChangeRules)
                case SupervisionDocumentKind.ChangeOrder:
                    if (commencement == null) return NotCommenced;
                    return contract is SupervisionContractStatus.ProvisionallyAccepted or SupervisionContractStatus.FinallyAccepted
                        ? $"{closed} — أمر التغيير لعقد لم يُستلم" : null;

                case SupervisionDocumentKind.ContractAnnex:
                    if (commencement == null) return NotCommenced;
                    return contract == SupervisionContractStatus.FinallyAccepted ? $"{closed} — ملحق أمر التغيير يسبق استلامه النهائي" : null;

                case SupervisionDocumentKind.ContractorWarning:
                    return contract is SupervisionContractStatus.Preparing or SupervisionContractStatus.Terminated or SupervisionContractStatus.FinallyAccepted
                        ? $"{closed} — الإنذار لمقاول عقد موقّع لم ينتهِ" : null;

                case SupervisionDocumentKind.ProvisionalCommittee or SupervisionDocumentKind.ProvisionalAcceptance when contract != SupervisionContractStatus.WorksEnded:
                    return contract is SupervisionContractStatus.ProvisionallyAccepted or SupervisionContractStatus.FinallyAccepted or SupervisionContractStatus.Terminated
                        ? $"{closed} — الاستلام المؤقت لعقد انتهت أعماله" : NotEnded;

                // لعقد مفسوخ أيضاً: تصفية حسابه تحتاج حصره ومطابقته
                case SupervisionDocumentKind.QualityReport or SupervisionDocumentKind.QuantitySurvey or SupervisionDocumentKind.PriceMatch or SupervisionDocumentKind.MaterialMatch:
                    if (commencement == null) return NotCommenced;
                    return contract switch
                    {
                        SupervisionContractStatus.WorksEnded or SupervisionContractStatus.ProvisionallyAccepted or SupervisionContractStatus.Terminated => null,
                        SupervisionContractStatus.FinallyAccepted => $"{closed} — لا تُعاد مطابقته",
                        _ => NotEnded
                    };

                case SupervisionDocumentKind.FinalCommittee or SupervisionDocumentKind.FinalAcceptance when contract != SupervisionContractStatus.ProvisionallyAccepted:
                    return contract is SupervisionContractStatus.FinallyAccepted or SupervisionContractStatus.Terminated
                        ? $"{closed} — الاستلام النهائي لعقد مستلم مؤقتاً" : "لم يُستلم العقد مؤقتاً — يسبقه محضر الاستلام المؤقت";

                case SupervisionDocumentKind.PenaltyLetter:
                    if (commencement == null) return NotCommenced;
                    if (contract == SupervisionContractStatus.FinallyAccepted) return $"{closed} — لا غرامة بعد الاستلام النهائي";
                    return ended == null && contract != SupervisionContractStatus.Terminated ? NotEnded : null;

                case SupervisionDocumentKind.InvestmentHandover or SupervisionDocumentKind.ContractorEvaluation when commencement == null:
                    return NotCommenced;

                default:
                    return null;
            }
        }

        // ════════════════════ حالة العقد يوم الوثيقة ════════════════════

        /// <summary>
        /// «مرحلة المشروع» على الورقة: حالة العقد في تاريخ الوثيقة من تواريخه، لا حالته الآن ولا يوم أُدخلت. ما تغيّره الوثيقة نفسها
        /// يأتي بعدها، ومثله ما تلاها من خطوات الاستلام في اليوم نفسه.
        /// </summary>
        /// <param name="accepted">يوم الكشف في محضري الاستلام المعمول بهما</param>
        public static SupervisionContractStatus StatusOn(SupervisionDocumentKind kind, DateTime date, SupervisionContract contract,
            IReadOnlyDictionary<SupervisionDocumentKind, DateTime> accepted)
        {
            // المفسوخ والملغى لا ورقة لتاريخهما: من يوم سُجّلا
            if (contract.Status is SupervisionContractStatus.Terminated or SupervisionContractStatus.Cancelled && contract.StatusSince.Date <= date.Date) return contract.Status;

            bool Reached(DateTime? day, SupervisionDocumentKind by)
            {
                if (day == null || kind == by || day.Value.Date > date.Date) return false;
                var own = Array.IndexOf(SupervisionAcceptanceRules.Steps, kind);
                return day.Value.Date < date.Date || own < 0 || own > Array.IndexOf(SupervisionAcceptanceRules.Steps, by);
            }
            DateTime? Accepted(SupervisionDocumentKind by) => accepted.TryGetValue(by, out var day) ? day : null;

            return Reached(Accepted(SupervisionDocumentKind.FinalAcceptance), SupervisionDocumentKind.FinalAcceptance) ? SupervisionContractStatus.FinallyAccepted
                : Reached(Accepted(SupervisionDocumentKind.ProvisionalAcceptance), SupervisionDocumentKind.ProvisionalAcceptance) ? SupervisionContractStatus.ProvisionallyAccepted
                : Reached(contract.ActualEndDate, SupervisionDocumentKind.EndOfWorks) ? SupervisionContractStatus.WorksEnded
                : Reached(contract.CommencementDate, SupervisionDocumentKind.Commencement) ? SupervisionContractStatus.Running
                : contract.CertifiedDate?.Date <= date.Date ? SupervisionContractStatus.AwaitingCommencement
                : contract.ContractDate?.Date <= date.Date ? SupervisionContractStatus.AwaitingCertification
                : SupervisionContractStatus.Preparing;
        }

        // ════════════════════ الإرسال للتوقيع ════════════════════

        /// <summary>ما يمنع إرسالها للتوقيع عدا اكتمال محتواها (null = لا مانع)</summary>
        public static string? SubmitProblem(SupervisionDocumentFacts facts)
        {
            if (!SupervisionSigningRules.IsElectronic(facts.Kind)) return "هذه ورقة تُؤرشف بصورتها الموقّعة، ولا تُرسل للتوقيع الإلكتروني";
            if (!IsEditable(facts.Status)) return $"الوثيقة {SupervisionRules.Name(facts.Status)}";
            return OwnerProblem(facts);
        }

        /// <summary>ما ينقص محتوى وثيقة إلكترونية حتى تُرسل للتوقيع (null = مكتملة)</summary>
        public static string? ContentProblem(SupervisionDocumentKind kind, SupervisionDocumentContent content) => kind switch
        {
            SupervisionDocumentKind.QualityReport when content.Inspected == 0 => "التقرير بلا فحوص ولا ملاحظات — أضف ما كشفت عليه اللجنة",
            SupervisionDocumentKind.QuantitySurvey when content.SurveyedLines == 0 => "لم تُكتب كمية المساحة لأي بند — أدخل كميات الحصر الفعلي أو استوردها من Excel",
            SupervisionDocumentKind.PriceMatch when content.PriceLines == 0 => "المطابقة بلا بنود — أدخل كميات الكشوف أو استوردها من Excel",
            SupervisionDocumentKind.PriceMatch when !content.SourceArchived => "تقرير الكميات المعتمد لم يُؤرشف — اختر تقريراً مؤرشفاً",
            SupervisionDocumentKind.MaterialMatch when content.MaterialLines == 0 && !content.HasSummary =>
                "المطابقة بلا مواد — أضفها أو استوردها من Excel، وإن لم يسحب المقاول مواد فاكتب ذلك في الملخص",
            SupervisionDocumentKind.ProvisionalAcceptance or SupervisionDocumentKind.FinalAcceptance when !content.SourceArchived =>
                "قرار تشكيل اللجنة لم يُعتمد — يُوقَّع ويُؤرشف قبل محضرها",
            SupervisionDocumentKind.ContractAnnex when !content.SourceArchived => "أمر التغيير لم يُعتمد — يُوقَّع ويُؤرشف قبل ملحقه",
            SupervisionDocumentKind.ContractorWarning when content.DeadlineOver => "مهلة الإنذار انتهت — اكتب مهلة قادمة قبل إرساله",
            SupervisionDocumentKind.ContractorEvaluation when content.MissingScores > 0 => $"بنود في البطاقة لم تُقيَّم: {content.MissingScores}",
            SupervisionDocumentKind.TenderSession => SupervisionTenderDocumentRules.SessionProblem(content),
            SupervisionDocumentKind.TenderAward => SupervisionTenderDocumentRules.AwardProblem(content),
            _ => null
        };

        /// <summary>مرحلة ما تخصه الوثيقة: عقد، أو عملية تعاقد</summary>
        private static string? OwnerProblem(SupervisionDocumentFacts facts) =>
            facts.Tender is { } tender ? SupervisionTenderDocumentRules.StageProblem(facts.Kind, tender) : ContractProblem(facts);

        /// <summary>مرحلة العقد وملاحظاته المفتوحة: عند الإرسال، وثانية عند الأرشفة (قد يتغير بينهما)</summary>
        private static string? ContractProblem(SupervisionDocumentFacts facts)
        {
            if (facts.ContractStatus is not { } contract) return null;
            if (StageProblem(facts.Kind, contract, facts.CommencementDate, facts.ActualEndDate) is string problem) return problem;
            if (facts.ChangeProblem != null) return facts.ChangeProblem;
            // عددها صفر في الـ DTO لما لا ينتظرها (ومنه محضر نهائي قراره الرفض: الملاحظات سببه)
            return facts.OpenFindings > 0
                ? $"على العقد ملاحظات مفتوحة ({facts.OpenFindings}) — تُغلق بزيارة ودليل قبل {(facts.Kind == SupervisionDocumentKind.PriceMatch ? "المطابقة المالية" : "الاستلام النهائي")}"
                : null;
        }

        // ════════════════════ الأرشفة ════════════════════

        /// <summary>تلزم صورة موقّعة مع التواقيع الإلكترونية: يوقّعها على الورق المقاول (الملحق والاستلام) ومندوب المالك أو المسلّم والمستلم، أو عضو لا يوقّع في النظام</summary>
        public static bool NeedsScan(SupervisionDocumentKind kind, int paperSigners) =>
            !SupervisionSigningRules.IsElectronic(kind) || paperSigners > 0
            || kind is SupervisionDocumentKind.ContractAnnex or SupervisionDocumentKind.ProvisionalAcceptance or SupervisionDocumentKind.InvestmentHandover;

        /// <summary>ما يمنع الأرشفة (null = لا مانع): لعلم الـ DTO ولمعالجي الأرشفة والتوقيع معاً</summary>
        public static string? ArchiveProblem(SupervisionDocumentFacts facts)
        {
            if (!SupervisionSigningRules.IsElectronic(facts.Kind)) return PaperProblem(facts);
            if (facts.Status != SupervisionDocumentStatus.PendingSignatures)
                return IsEditable(facts.Status) ? "تُرسل للتوقيع أولاً، وتُؤرشف باكتمال تواقيعها" : $"الوثيقة {SupervisionRules.Name(facts.Status)}";
            if (facts.PendingSignatures > 0) return $"لم تكتمل التواقيع (بقي {facts.PendingSignatures})";
            if (NeedsScan(facts.Kind, facts.PaperSigners) && !facts.HasScan) return NoScan;
            return OwnerProblem(facts);
        }

        private static string? PaperProblem(SupervisionDocumentFacts facts)
        {
            if (facts.Kind == SupervisionDocumentKind.FieldVisit && !facts.ResultsEntered) return "أدخل نتائج الزيارة أولاً";
            if (!facts.HasScan) return NoScan;
            var (contract, commencement) = (facts.ContractStatus, facts.CommencementDate);
            switch (facts.Kind)
            {
                case SupervisionDocumentKind.Commencement when contract != SupervisionContractStatus.AwaitingCommencement:
                    return contract switch
                    {
                        SupervisionContractStatus.Preparing => "العقد قيد الإعداد — سجّل توقيعه وتصديقه أولاً",
                        SupervisionContractStatus.AwaitingCertification => "العقد بانتظار التصديق — سجّل تصديقه أولاً",
                        SupervisionContractStatus.Cancelled or SupervisionContractStatus.Terminated => $"العقد {SupervisionRules.Name(contract.Value)} — لا تُسجَّل مباشرته",
                        _ => "سُجّلت مباشرة هذا العقد بوثيقة أخرى"
                    };
                case SupervisionDocumentKind.EndOfWorks when contract != SupervisionContractStatus.Running:
                    return contract is SupervisionContractStatus.Preparing or SupervisionContractStatus.AwaitingCertification or SupervisionContractStatus.AwaitingCommencement
                        ? NotCommenced
                        : $"العقد {SupervisionRules.Name(contract!.Value)} — كتاب الانتهاء لعقد قيد التنفيذ";
                case SupervisionDocumentKind.EndOfWorks when facts.EffectiveDate < commencement:
                    return $"تاريخ انتهاء الأعمال قبل تاريخ المباشرة ({commencement:yyyy/MM/dd}) — صحّحه";
                case SupervisionDocumentKind.QuantityReport when commencement == null:
                    return NotCommenced;
                default:
                    return null;
            }
        }

        // ════════════════════ الإعادة إلى مسودة ════════════════════

        /// <summary>
        /// وثيقة تقوم على أخرى للعقد (انتهاء أعماله أو أوامر تغييره أو استلامه المؤقت أو قرار لجنته أو حصره). إرسالها للتوقيع يمسّ العقد كما تمسّه
        /// إعادة تلك إلى مسودة، فرمز تزامنه لا يقبلهما معاً في اللحظة نفسها.
        /// </summary>
        public static bool BuildsOnOthers(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.ChangeOrder or SupervisionDocumentKind.ContractAnnex or SupervisionDocumentKind.PenaltyLetter or SupervisionDocumentKind.PriceMatch or SupervisionDocumentKind.ProvisionalCommittee
                or SupervisionDocumentKind.ProvisionalAcceptance or SupervisionDocumentKind.FinalCommittee or SupervisionDocumentKind.FinalAcceptance;

        /// <summary>
        /// ما يمنع إعادة وثيقة إلى مسودة (null = لا مانع): أثرها على العقد يُتراجع عنه ما لم يُبنَ عليه ما بعده (وما بُني عليها
        /// بعينها يفحصه المعالج). وما في طريقه إلى التواقيع يُسحب، وزيارة أُلغيت تعود مخططة.
        /// </summary>
        public static string? ReturnProblem(SupervisionDocumentFacts facts)
        {
            var (kind, contract) = (facts.Kind, facts.ContractStatus);
            if (facts.Status == SupervisionDocumentStatus.Draft) return "الوثيقة مسودة أصلاً";
            if (facts.Status == SupervisionDocumentStatus.Rejected) return "الوثيقة مرفوضة — تُعدَّل وتُرسل من جديد";
            if (facts.Status != SupervisionDocumentStatus.Archived) return null;
            if (facts.Tender is { } tender) return SupervisionTenderDocumentRules.ReturnProblem(kind, tender);
            if (contract == SupervisionContractStatus.FinallyAccepted && kind != SupervisionDocumentKind.FinalAcceptance && !OutlivesContract(kind))
                return "العقد مستلم نهائياً — أعد محضر استلامه النهائي إلى مسودة أولاً";
            // محضر استلام «مرفوض» أُرشف بلا أثر، فلا تمنعه مرحلة العقد
            var effective = facts.EffectiveDate != null;
            return (kind, contract) switch
            {
                (SupervisionDocumentKind.Commencement, SupervisionContractStatus.WorksEnded) => "سُجّل انتهاء أعمال العقد — أعد كتاب الانتهاء إلى مسودة أولاً",
                (SupervisionDocumentKind.Commencement or SupervisionDocumentKind.EndOfWorks or SupervisionDocumentKind.ChangeOrder, SupervisionContractStatus.ProvisionallyAccepted) =>
                    "استُلم العقد مؤقتاً — أعد محضر استلامه المؤقت إلى مسودة أولاً",
                (SupervisionDocumentKind.Commencement, not SupervisionContractStatus.Running)
                    or (SupervisionDocumentKind.EndOfWorks, not SupervisionContractStatus.WorksEnded) => $"العقد {SupervisionRules.Name(contract!.Value)} — لا يُتراجع عن الوثيقة",
                (SupervisionDocumentKind.ProvisionalAcceptance, not SupervisionContractStatus.ProvisionallyAccepted) when effective =>
                    $"العقد {SupervisionRules.Name(contract!.Value)} — لا يُتراجع عن استلامه المؤقت",
                _ => null
            };
        }
    }
}
