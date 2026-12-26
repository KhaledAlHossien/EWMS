using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Queries.GetById
{
    public record GetSupervisionContractorByIdQuery(int Id) : IRequest<SupervisionContractorDto>;
}
