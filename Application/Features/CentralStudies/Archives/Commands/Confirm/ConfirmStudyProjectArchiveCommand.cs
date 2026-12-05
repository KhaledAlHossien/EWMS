using Application.DTOs.Response;
using MediatR;

namespace Application.Features.CentralStudies.Archives.Commands.Confirm
{
    /// <summary>«تمّت الطباعة والأرشفة»: يُقفل المخططات ويُرسل تسليم المشروع للتوقيع</summary>
    public record ConfirmStudyProjectArchiveCommand(int ProjectId) : IRequest<StudyProjectArchiveDto>;
}
