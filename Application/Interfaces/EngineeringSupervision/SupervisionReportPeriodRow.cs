namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>فترة محضر حصر مؤرشف (تداخل الفترات، وآخر محضر)</summary>
    public sealed record SupervisionReportPeriodRow(int DocumentId, string Number, DateTime PeriodFrom, DateTime PeriodTo, bool IsCumulative, bool IsFinal);
}
