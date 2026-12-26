using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Certify
{
    public record CertifySupervisionContractCommand(int Id, SupervisionContractCertifyFormDto Dto) : IRequest<SupervisionContractDto>;
}
