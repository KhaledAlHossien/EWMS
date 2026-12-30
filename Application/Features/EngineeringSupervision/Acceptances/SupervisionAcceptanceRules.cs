using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Acceptances
{
    /// <summary>قواعد محضري الاستلام المؤقت والنهائي، وخطوات الاستلام في العقد بترتيبها</summary>
    public static class SupervisionAcceptanceRules
    {
        /// <summary>تاريخ أبعد منه عن يوم الكشف خطأ في كتابة السنة</summary>
        private const int MaxWarrantyYears = 10;

        public static readonly SupervisionDocumentKind[] Kinds = [SupervisionDocumentKind.ProvisionalAcceptance, SupervisionDocumentKind.FinalAcceptance];

        public static bool IsAcceptance(int kind) => Kinds.Contains((SupervisionDocumentKind)kind);

        /// <summary>القرار الذي يشكّل لجنة المحضر</summary>
        public static SupervisionDocumentKind CommitteeOf(SupervisionDocumentKind acceptance) =>
            acceptance == SupervisionDocumentKind.FinalAcceptance ? SupervisionDocumentKind.FinalCommittee : SupervisionDocumentKind.ProvisionalCommittee;

        public static string NoCommittee(SupervisionDocumentKind committee) =>
            $"لا {SupervisionRules.Name(committee)} لهذا العقد — أضفه أولاً: أعضاؤه هم من يوقّع المحضر";

        /// <summary>تقارير تسبق محضر الاستلام المؤقت؛ غيابها تنبيه لا منع</summary>
        public static readonly SupervisionDocumentKind[] Reports =
        [
            SupervisionDocumentKind.QualityReport, SupervisionDocumentKind.QuantitySurvey, SupervisionDocumentKind.PriceMatch, SupervisionDocumentKind.MaterialMatch
        ];

        public static readonly SupervisionDocumentKind[] Steps =
        [
            SupervisionDocumentKind.EndOfWorks, SupervisionDocumentKind.ProvisionalCommittee, .. Reports, SupervisionDocumentKind.PenaltyLetter,
            SupervisionDocumentKind.ProvisionalAcceptance, SupervisionDocumentKind.InvestmentHandover, SupervisionDocumentKind.FinalCommittee,
            SupervisionDocumentKind.FinalAcceptance, SupervisionDocumentKind.ContractorEvaluation
        ];

        /// <summary>وثيقة واحدة معمول بها منه لكل عقد: لا تُضاف ثانية ما دامت الأولى قائمة</summary>
        public static bool IsSingle(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.EndOfWorks or SupervisionDocumentKind.PenaltyLetter || Kinds.Contains(kind);

        /// <summary>أُرشفت؛ ومحضر استلام «مرفوض» مؤرشف لم يُتم خطوته</summary>
        public static bool IsDone(SupervisionDocumentKind kind, SupervisionDocumentStatus status, bool effective) =>
            status == SupervisionDocumentStatus.Archived && (effective || !Kinds.Contains(kind));

        /// <summary>ما لا يصح في يوم الكشف (null = صحيح)</summary>
        /// <param name="earliest">انتهاء الأعمال للمؤقت، ويوم الاستلام المؤقت للنهائي</param>
        public static string? InspectionProblem(SupervisionDocumentKind kind, DateTime inspection, DateTime? earliest) =>
            inspection >= earliest || earliest == null ? null
                : kind == SupervisionDocumentKind.FinalAcceptance ? $"يوم الكشف قبل الاستلام المؤقت ({earliest:yyyy/MM/dd})"
                : $"يوم الكشف قبل انتهاء أعمال العقد ({earliest:yyyy/MM/dd})";

        /// <summary>فترة الضمان: ما كُتب، وإلا من يوم الكشف ولمدة الضمان في العقد</summary>
        public static (DateTime Start, DateTime End) Warranty(DateTime inspection, DateTime? start, DateTime? end, int months)
        {
            var from = start?.Date ?? inspection;
            var to = end?.Date ?? from.AddMonths(months);
            if (to < from) throw new InvalidOperationException($"نهاية الضمان ({to:yyyy/MM/dd}) قبل بدايته ({from:yyyy/MM/dd})");
            if (from < inspection.AddYears(-1) || to > inspection.AddYears(MaxWarrantyYears))
                throw new InvalidOperationException("فترة الضمان بعيدة عن يوم الكشف — راجع تاريخيها");
            return (from, to);
        }
    }
}
