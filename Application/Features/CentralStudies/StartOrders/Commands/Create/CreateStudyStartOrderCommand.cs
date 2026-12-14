using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.StartOrders.Commands.Create
{
    public record CreateStudyStartOrderCommand(StudyStartOrderFormDto Dto) : IRequest<StudyStartOrderDto>;
}
