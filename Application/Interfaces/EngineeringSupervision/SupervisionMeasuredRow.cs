namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>سطر من محضر حصر مؤرشف (لحساب المتراكم)</summary>
    public sealed record SupervisionMeasuredRow(int ReportId, DateTime PeriodTo, bool IsCumulative, int ContractItemId,
        decimal? ExecutionQuantity, decimal? SupervisionQuantity, decimal? SurveyQuantity);
}
