using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Archives.Commands.Confirm
{
    /// <summary>«تمّت الطباعة والأرشفة»: يُقفل المخططات، والمشروع بانتظار تأكيد تسليمه (الديوان أو التنسيق والارتباط)</summary>
    public record ConfirmStudyProjectArchiveCommand(int ProjectId) : IRequest<StudyProjectArchiveDto>;
}
