using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Stages.Commands.Update
{
    public record UpdateStudyStageCommand(int Id, StudyStageFormDto Dto) : IRequest<ProjectStageDto>;
}
