using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Warnings.Commands.Update
{
    public record UpdateSupervisionWarningCommand(int Id, SupervisionWarningFormDto Dto) : IRequest<SupervisionWarningDto>;
}
