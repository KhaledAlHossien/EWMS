using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Queries.GetById
{
    public record GetSupervisionMaterialReportByIdQuery(int Id) : IRequest<SupervisionMaterialReportDto>;
}
