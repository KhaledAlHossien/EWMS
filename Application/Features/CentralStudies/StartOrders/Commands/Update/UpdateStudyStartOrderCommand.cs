using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.StartOrders.Commands.Update
{
    public record UpdateStudyStartOrderCommand(int Id, StudyStartOrderFormDto Dto) : IRequest<StudyStartOrderDto>;
}
