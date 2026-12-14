using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.StartOrders.Commands.Submit
{
    public record SubmitStudyStartOrderCommand(int Id) : IRequest<StudyStartOrderDto>;
}
