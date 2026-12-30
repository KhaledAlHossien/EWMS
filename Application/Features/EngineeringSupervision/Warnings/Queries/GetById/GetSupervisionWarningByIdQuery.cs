using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Warnings.Queries.GetById
{
    public record GetSupervisionWarningByIdQuery(int Id) : IRequest<SupervisionWarningDto>;
}
