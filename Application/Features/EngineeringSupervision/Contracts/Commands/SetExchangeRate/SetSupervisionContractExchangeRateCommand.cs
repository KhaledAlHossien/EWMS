using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.SetExchangeRate
{
    public record SetSupervisionContractExchangeRateCommand(int Id, SupervisionExchangeRateFormDto Dto) : IRequest<SupervisionContractDto>;
}
