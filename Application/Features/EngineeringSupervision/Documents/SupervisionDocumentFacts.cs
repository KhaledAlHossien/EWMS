using Application.Features.EngineeringSupervision.Tenders;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>ما تقرؤه قواعد دورة الوثيقة منها ومن عقدها (مأخوذ من الـ DTO، فعلم الصفحة وفحص المعالج من قراءة واحدة)</summary>
    /// <param name="ResultsEntered">أُدخلت نتائج الزيارة (true لغير الزيارات)</param>
    /// <param name="PendingSignatures">تواقيع إلكترونية لم تُستكمل</param>
    /// <param name="PaperSigners">أعضاء لجنة يوقّعون على الورق (لا حساب لهم أو لا صلاحية توقيع)</param>
    /// <param name="OpenFindings">ملاحظات العقد المفتوحة (للأنواع التي تنتظر إغلاقها، وصفر لغيرها)</param>
    /// <param name="ChangeProblem">ما يمنع أمر تغيير الآن: حدّه وكمياته ودراسته وكتاب غرامة العقد (يُحسب في التفاصيل والمعالجات، لا في القوائم)</param>
    /// <param name="Tender">عملية التعاقد، لمحضر الجلسة وكتاب الترسية وإخطارها</param>
    public sealed record SupervisionDocumentFacts(SupervisionDocumentKind Kind, SupervisionDocumentStatus Status, bool HasScan, bool ResultsEntered,
        DateTime? EffectiveDate, SupervisionContractStatus? ContractStatus, DateTime? CommencementDate, DateTime? ActualEndDate,
        int PendingSignatures, int PaperSigners, int OpenFindings, SupervisionTenderFacts? Tender = null, string? ChangeProblem = null);
}
