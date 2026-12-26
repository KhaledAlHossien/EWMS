using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.Update
{
    public record UpdateSupervisionContractorCommand(int Id, SupervisionContractorFormDto Dto) : IRequest<SupervisionContractorDto>;
}
