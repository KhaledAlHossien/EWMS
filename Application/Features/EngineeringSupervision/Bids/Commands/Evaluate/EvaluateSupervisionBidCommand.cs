using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Evaluate
{
    /// <param name="Phase">مغلف الوثائق أو المغلف الفني</param>
    public record EvaluateSupervisionBidCommand(int Id, SupervisionTenderPhase Phase, SupervisionBidEvaluationDto Dto) : IRequest<SupervisionBidDto>;
}
