using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Withdraw
{
    public record WithdrawSupervisionBidCommand(int Id, SupervisionBidWithdrawDto Dto) : IRequest<SupervisionBidDto>;
}
