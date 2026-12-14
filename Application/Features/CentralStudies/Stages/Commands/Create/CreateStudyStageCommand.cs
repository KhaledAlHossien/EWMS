using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Stages.Commands.Create
{
    public record CreateStudyStageCommand(StudyStageFormDto Dto) : IRequest<ProjectStageDto>;
}
