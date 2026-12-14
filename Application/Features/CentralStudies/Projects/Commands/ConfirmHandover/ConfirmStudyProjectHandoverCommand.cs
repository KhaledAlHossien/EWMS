using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ConfirmHandover
{
    /// <summary>تأكيد تسليم المشروع بعد الطباعة والأرشفة (الديوان أو التنسيق والارتباط): يكتمل المشروع</summary>
    public record ConfirmStudyProjectHandoverCommand(int ProjectId) : IRequest<StudyProjectDto>;
}
