using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.ChangeStatus
{
    public record ChangeSupervisionContractorStatusCommand(int Id, SupervisionContractorStatusFormDto Dto) : IRequest<SupervisionContractorDto>;
}
