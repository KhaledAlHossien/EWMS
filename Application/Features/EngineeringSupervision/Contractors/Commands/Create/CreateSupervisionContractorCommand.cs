using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.Create
{
    public record CreateSupervisionContractorCommand(SupervisionContractorFormDto Dto) : IRequest<SupervisionContractorDto>;
}
