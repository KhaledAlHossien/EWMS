using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>ما تحتاجه قواعد وثائق التعاقد من عمليتها</summary>
    /// <param name="Phase">لمحضر الجلسة: وثائق أو فني أو مالي</param>
    /// <param name="HasPrices">أُدخل سعر لأحد عروضها (فلا يُتراجع عما سبق فتح المالي)</param>
    /// <param name="WinnerStatus">لكتاب الترسية المحفوظ: حالة العرض الذي يرسي عليه الآن</param>
    /// <param name="ReserveStatus">لكتاب الترسية المحفوظ: حالة الاحتياط الآن (فارغة = بلا احتياط)</param>
    /// <param name="AwardDeadline">مهلة الفائز المسجَّلة على العملية (لإخطار أُرشف: فارغة إن لم يكن آخر إخطاراتها)</param>
    public sealed record SupervisionTenderFacts(SupervisionTenderPath Path, SupervisionTenderStatus Status, SupervisionTenderPhase? Phase,
        bool HasPrices, SupervisionBidStatus? WinnerStatus, SupervisionBidStatus? ReserveStatus, DateTime? AwardDeadline);
}
