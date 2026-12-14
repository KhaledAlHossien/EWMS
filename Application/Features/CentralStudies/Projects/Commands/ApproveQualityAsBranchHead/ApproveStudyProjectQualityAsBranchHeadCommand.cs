using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ApproveQualityAsBranchHead
{
    /// <summary>توقيع رئيس الفرع بالموافقة على اعتماد ضبط الجودة (2026-12-12): ينتقل المشروع إلى مخطط التنفيذ الزمني</summary>
    public record ApproveStudyProjectQualityAsBranchHeadCommand(int Id) : IRequest<StudyProjectDto>;
}
