using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Tasks.Commands.Update
{
    public record UpdateStudyTaskCommand(int Id, StudyTaskFormDto Dto) : IRequest<StageTaskDto>;
}
