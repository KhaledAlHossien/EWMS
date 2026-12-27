using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetById
{
    public record GetSupervisionQuantityReportByIdQuery(int Id, bool AllItems) : IRequest<SupervisionQuantityReportDto>;
}
