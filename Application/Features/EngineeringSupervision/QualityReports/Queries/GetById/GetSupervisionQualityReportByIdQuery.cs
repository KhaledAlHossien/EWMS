using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.QualityReports.Queries.GetById
{
    public record GetSupervisionQualityReportByIdQuery(int Id) : IRequest<SupervisionQualityReportDto>;
}
