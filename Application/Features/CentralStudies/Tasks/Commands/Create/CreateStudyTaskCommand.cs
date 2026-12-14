using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Tasks.Commands.Create
{
    public record CreateStudyTaskCommand(StudyTaskFormDto Dto) : IRequest<StageTaskDto>;
}
