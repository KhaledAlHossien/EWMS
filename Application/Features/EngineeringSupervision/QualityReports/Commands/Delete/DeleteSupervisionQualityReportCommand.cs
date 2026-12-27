using MediatR;

namespace Application.Features.EngineeringSupervision.QualityReports.Commands.Delete
{
    public record DeleteSupervisionQualityReportCommand(int Id) : IRequest<Unit>;
}
