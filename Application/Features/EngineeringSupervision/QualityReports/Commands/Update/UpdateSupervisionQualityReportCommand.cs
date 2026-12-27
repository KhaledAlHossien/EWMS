using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.QualityReports.Commands.Update
{
    public record UpdateSupervisionQualityReportCommand(int Id, SupervisionQualityReportFormDto Dto) : IRequest<SupervisionQualityReportDto>;
}
