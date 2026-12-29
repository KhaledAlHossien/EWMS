using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>المعايير الافتراضية، ونتيجة تقييم العرض، والتنسيب</summary>
    public static partial class SupervisionTenderRules
    {
        /// <summary>أقصى مجموع لعلامات مرحلة (بطاقة التحليل الفني 100، ومع المعدات 130)</summary>
        public const decimal MaxPhaseScore = 500m;

        /// <summary>معايير الوثائق كما في «بطاقة التحليل الفني» وإعلاناتهم؛ الأولان لا يُقبل العرض بدونهما</summary>
        private static readonly (string Title, decimal Max, bool Mandatory)[] DocumentsCard =
        [
            ("السجل التجاري أو الصناعي", 10, true),
            ("عضوية نقابة المقاولين", 10, true),
            ("عقود أو ملفات أعمال مشابهة", 30, false),
            ("الكادر الفني المعتمد", 20, false),
            ("عمل سابق مع الإدارة", 10, false),
            ("هيكلية الشركة", 10, false),
            ("خطة تنفيذ أولية ببرنامج زمني", 10, false)
        ];

        /// <summary>محتوى المغلف الفني كما يذكره إعلان المغلفات الثلاثة؛ جدول علاماته في نموذجهم فارغ، فالأوزان اقتراح يُعدَّل لكل عملية</summary>
        private static readonly (string Title, decimal Max, bool Mandatory)[] TechnicalCard =
        [
            ("المواصفات الفنية والمخططات والحمولات", 40, false),
            ("نوع المواد المستخدمة", 30, false),
            ("التجهيزات الملحقة", 15, false),
            ("الكتالوجات وشهادات الضمان", 15, false)
        ];

        /// <summary>يُضاف في المشاريع التي تحتاج آليات (بطاقة التحليل الفني)</summary>
        public static SupervisionTenderCriterion MachineryCriterion() =>
            new() { Phase = SupervisionTenderPhase.Documents, Title = "المعدات والآليات", MaxScore = 30, SortOrder = 8 };

        public static List<SupervisionTenderCriterion> DefaultCriteria(SupervisionTenderPath path) =>
            [
                .. HasDocuments(path) ? Card(SupervisionTenderPhase.Documents, DocumentsCard) : [],
                .. HasTechnical(path) ? Card(SupervisionTenderPhase.Technical, TechnicalCard) : []
            ];

        private static IEnumerable<SupervisionTenderCriterion> Card(SupervisionTenderPhase phase, (string Title, decimal Max, bool Mandatory)[] rows) =>
            rows.Select((r, i) => new SupervisionTenderCriterion { Phase = phase, Title = r.Title, MaxScore = r.Max, IsMandatory = r.Mandatory, SortOrder = i + 1 });

        // ════════════════════ نتيجة التقييم ════════════════════

        /// <summary>
        /// سبب استبعاد عرض من مرحلته (null = ناجح): استبعدته اللجنة بسبب كتبته، أو نقص شرط لازم، أو لم يبلغ حد النجاح؛ وفي
        /// الوثائق ينقصه التأمين الأولي أيضاً.
        /// </summary>
        /// <param name="scores">علامة كل معيار من معايير المرحلة</param>
        /// <param name="guaranteeProblem">من GuaranteeProblem؛ للوثائق وحدها</param>
        public static string? FailureReason(IReadOnlyCollection<(SupervisionTenderCriterion Criterion, decimal Score)> scores, decimal pass, string? committeeReason,
            string? guaranteeProblem)
        {
            if (committeeReason != null) return committeeReason;
            var missing = scores.Where(s => s.Criterion.IsMandatory && s.Score == 0).Select(s => s.Criterion.Title).ToList();
            if (missing.Count > 0) return $"شرط لازم غير متوفر: {string.Join("، ", missing)}";
            if (guaranteeProblem != null) return guaranteeProblem;
            var total = scores.Sum(s => s.Score);
            return total < pass ? $"علامته {SupervisionChanges.Number(total)} أقل من حد النجاح {SupervisionChanges.Number(pass)}" : null;
        }

        /// <summary>التأمين الأولي المحجوز على العرض دون المطلوب (null = كافٍ، أو معفى، أو لا تأمين في الإعلان)</summary>
        public static string? GuaranteeProblem(decimal required, SupervisionCurrency currency, IEnumerable<SupervisionGuarantee> guarantees)
        {
            var held = guarantees.Where(g => g.Status == SupervisionGuaranteeStatus.Held).ToList();
            return GuaranteeProblem(required, currency, held.Any(g => g.Form == SupervisionGuaranteeForm.Exemption), held.Where(g => g.Currency == currency).Sum(g => g.Amount));
        }

        /// <param name="held">المحجوز بعملة العملية</param>
        public static string? GuaranteeProblem(decimal required, SupervisionCurrency currency, bool exempt, decimal held)
        {
            if (exempt || held >= required) return null;
            return held == 0 ? "لم يُقدَّم التأمين الأولي المطلوب"
                : $"تأمينه الأولي {SupervisionChanges.Number(held)} أقل من المطلوب {SupervisionChanges.Number(required)} {SupervisionRules.Name(currency)}";
        }

        // ════════════════════ التنسيب ════════════════════

        /// <summary>
        /// ترتيب العروض المسعّرة: بالأرخص، وفي متعدد المراحل بالنتيجة الموزونة = العلامة الفنية من مئة × وزنها + (أقل سعر ÷ سعره × 100) ×
        /// الباقي. المتساويان في الترتيب متساويان في الرتبة.
        /// </summary>
        /// <param name="technicalMax">مجموع علامات المعايير الفنية</param>
        public static Dictionary<int, SupervisionBidRank> Rank(SupervisionTenderPath path, decimal? technicalWeight, decimal technicalMax,
            IReadOnlyCollection<(int BidId, decimal? TechnicalScore, decimal Price)> bids)
        {
            if (bids.Count == 0) return [];
            var weighted = HasTechnical(path);
            var weight = (technicalWeight ?? 0) / 100m;
            var lowest = bids.Min(b => b.Price);
            var rows = bids.Select(b =>
            {
                var financial = Round(lowest / b.Price * 100m);
                decimal? technical = weighted && technicalMax > 0 ? Round((b.TechnicalScore ?? 0) / technicalMax * 100m) : null;
                decimal? final = weighted ? Round((technical ?? 0) * weight + lowest / b.Price * 100m * (1 - weight)) : null;
                return (b.BidId, b.Price, Financial: financial, Technical: technical, Final: final);
            }).ToList();
            bool Better((int BidId, decimal Price, decimal Financial, decimal? Technical, decimal? Final) a,
                (int BidId, decimal Price, decimal Financial, decimal? Technical, decimal? Final) b) =>
                a.Final is decimal x && b.Final is decimal y && x != y ? x > y : a.Price < b.Price;
            return rows.ToDictionary(r => r.BidId, r => new SupervisionBidRank(1 + rows.Count(other => Better(other, r)), r.Technical, r.Financial, r.Final));
        }

        private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

        /// <summary>تنبيه لا منع: عرض وحيد وصل إلى المالي، وما يقوله دليلهم فيه لكل مسار</summary>
        public static string LoneBid(SupervisionTenderPath path) => HasDocuments(path)
            ? "عرض وحيد ينافس — الأصل إعلان الفشل ما لم يُقرَّر قبوله بسبب مكتوب"
            : "عرض وحيد — الشراء المباشر بعرضين على الأقل، إلا بحصرية مثبتة في المبررات";

        /// <summary>سعر العرض % من السعر السري أو الكلفة التقديرية</summary>
        public static decimal? PercentOf(decimal? price, decimal? reference) =>
            price is decimal p && reference is decimal r and > 0 ? Round(p / r * 100m) : null;
    }
}
