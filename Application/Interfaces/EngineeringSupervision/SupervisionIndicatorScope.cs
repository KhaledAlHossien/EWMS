using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>حدّ المؤشرات وفلاترها. المدى من From (داخل) إلى Until (خارج)</summary>
    /// <param name="BranchId">فارغ = كل الفروع</param>
    /// <param name="Path">مسار العملية؛ يستبعد عقداً أُضيف بلا عملية تعاقد</param>
    /// <param name="RequestingParty">الجهة الطالبة كما كُتبت في العملية؛ كذلك</param>
    public sealed record SupervisionIndicatorScope(int? BranchId, int? ProjectId, SupervisionTenderPath? Path, int? ContractorId, string? RequestingParty,
        DateTime From, DateTime Until);
}
