using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.SetSecretValue
{
    public record SetSupervisionTenderSecretValueCommand(int Id, SupervisionTenderSecretValueDto Dto) : IRequest<SupervisionTenderDto>;
}
