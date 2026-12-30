using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>أمر تغيير معتمد بأثره</summary>
    public sealed record SupervisionChangeIndicatorRow(DateTime Date, SupervisionChangeRequester RequestedBy, SupervisionCurrency Currency, decimal Value, int ExtensionDays, int JustifiedDays);
}
