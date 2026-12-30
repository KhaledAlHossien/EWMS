using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Warnings.Commands.Create
{
    public record CreateSupervisionWarningCommand(SupervisionWarningFormDto Dto) : IRequest<SupervisionWarningDto>;
}
