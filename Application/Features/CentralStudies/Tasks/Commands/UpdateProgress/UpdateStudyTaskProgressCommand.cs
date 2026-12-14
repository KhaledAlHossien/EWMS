using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Tasks.Commands.UpdateProgress
{
    public record UpdateStudyTaskProgressCommand(int Id, StudyTaskProgressDto Dto) : IRequest<StageTaskDto>;
}
