using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>ما يُفحص في محضر جلسة فض قبل إرساله للتوقيع</summary>
    /// <param name="Unfinished">عروض في مرحلة الجلسة لم تُقيَّم، أو لم يُدخل سعرها في المالية</param>
    /// <param name="AllDeclared">لم تمتنع اللجنة عن إقرار: البنود الثلاثة، ومعها إقرارا المالية إن سُئلت عنهما</param>
    /// <param name="RecommendedStatus">للمالية: حالة العرض الموصى به الآن؛ null = توصي بإعلان الفشل</param>
    public sealed record SupervisionSessionContent(SupervisionTenderPhase Phase, int Unfinished, bool AllDeclared, SupervisionBidStatus? RecommendedStatus,
        bool? IsUnanimous);
}
