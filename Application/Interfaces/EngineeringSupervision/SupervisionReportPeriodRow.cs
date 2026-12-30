using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>فترة محضر حصر أو حصر فعلي مؤرشف (تداخل الفترات، وآخر محضر)</summary>
    public sealed record SupervisionReportPeriodRow(int DocumentId, SupervisionDocumentKind Kind, string Number, DateTime PeriodFrom, DateTime PeriodTo,
        bool IsCumulative, bool IsFinal, DateTime DocumentDate);
}
