using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ReferToQuality
{
    /// <summary>إحالة المشروع إلى ضبط الجودة بعد إغلاق كل مراحل العمل (خطوة إلزامية في المسارين)</summary>
    public record ReferStudyProjectToQualityCommand(int Id) : IRequest<StudyProjectDto>;
}
