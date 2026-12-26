using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ChangeEndDate
{
    /// <summary>تعديل تاريخ النهاية المخطط بسبب (StudyEndDateRules)</summary>
    public record ChangeStudyProjectEndDateCommand(int Id, StudyEndDateFormDto Dto) : IRequest<StudyProjectDto>;
}
