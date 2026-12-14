using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ReturnFromQuality
{
    /// <summary>إعادة المشروع من ضبط الجودة إلى الأقسام بسبب (ملاحظات على عملها)؛ يُحال إليه من جديد بعد التصحيح</summary>
    public record ReturnStudyProjectFromQualityCommand(int Id, string Reason) : IRequest<StudyProjectDto>;
}
