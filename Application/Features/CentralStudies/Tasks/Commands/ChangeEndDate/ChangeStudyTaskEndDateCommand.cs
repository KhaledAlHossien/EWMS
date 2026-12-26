using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Tasks.Commands.ChangeEndDate
{
    /// <summary>تعديل تاريخ النهاية المخطط بسبب (StudyEndDateRules)</summary>
    public record ChangeStudyTaskEndDateCommand(int Id, StudyEndDateFormDto Dto) : IRequest<StageTaskDto>;
}
