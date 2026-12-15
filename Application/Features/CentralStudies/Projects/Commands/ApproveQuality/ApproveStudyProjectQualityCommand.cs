using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ApproveQuality
{
    /// <summary>اعتماد خطوة ضبط الجودة بتوقيع رئيسه — بعدها الجدول الزمني لتنفيذ المشروع ثم الطباعة والأرشفة ثم تسليم المشروع</summary>
    public record ApproveStudyProjectQualityCommand(int Id) : IRequest<StudyProjectDto>;
}
