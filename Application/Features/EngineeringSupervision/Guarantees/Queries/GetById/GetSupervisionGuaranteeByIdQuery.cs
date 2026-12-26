using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Queries.GetById
{
    public record GetSupervisionGuaranteeByIdQuery(int Id) : IRequest<SupervisionGuaranteeDto>;
}
