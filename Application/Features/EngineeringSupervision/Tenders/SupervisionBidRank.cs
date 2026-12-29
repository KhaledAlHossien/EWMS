namespace Application.Features.EngineeringSupervision.Tenders
{
    /// <summary>رتبة عرض ونتيجته: الفنية والموزونة لمتعدد المراحل وحده</summary>
    public sealed record SupervisionBidRank(int Rank, decimal? TechnicalPercent, decimal FinancialPercent, decimal? FinalPercent);
}
