using Application.DTOs.Response;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ApproveQuality
{
    /// <summary>اعتماد خطوة ضبط الجودة بتوقيع رئيسه — بعدها يُطلب إنجاز المشروع</summary>
    public record ApproveStudyProjectQualityCommand(int Id) : IRequest<StudyProjectDto>;
}
