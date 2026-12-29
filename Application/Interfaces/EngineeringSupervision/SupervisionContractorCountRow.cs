using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionContractorCountRow(SupervisionContractorStatus Status, string? Specialty, int Count);
}
