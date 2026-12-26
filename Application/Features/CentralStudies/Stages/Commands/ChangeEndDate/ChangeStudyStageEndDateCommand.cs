using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Stages.Commands.ChangeEndDate
{
    /// <summary>تعديل تاريخ النهاية المخطط بسبب (StudyEndDateRules)</summary>
    public record ChangeStudyStageEndDateCommand(int Id, StudyEndDateFormDto Dto) : IRequest<ProjectStageDto>;
}
