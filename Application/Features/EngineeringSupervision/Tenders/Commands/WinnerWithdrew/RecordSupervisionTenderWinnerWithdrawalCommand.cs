using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.WinnerWithdrew
{
    public record RecordSupervisionTenderWinnerWithdrawalCommand(int Id, SupervisionReasonDto Dto) : IRequest<SupervisionTenderDto>;
}
