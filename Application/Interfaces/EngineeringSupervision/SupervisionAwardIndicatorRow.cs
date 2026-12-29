namespace Application.Interfaces.EngineeringSupervision
{
    /// <param name="ClosedAt">نهاية تقديم عمليتها (موعد فتح العروض)</param>
    public sealed record SupervisionAwardIndicatorRow(DateTime AwardedAt, DateTime? ClosedAt);
}
