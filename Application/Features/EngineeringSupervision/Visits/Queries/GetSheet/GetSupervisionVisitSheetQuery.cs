using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Queries.GetSheet
{
    public record GetSupervisionVisitSheetQuery(int Id) : IRequest<SupervisionVisitSheetDto>;
}
