using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.ReturnQualityAsBranchHead
{
    /// <summary>رفض رئيس الفرع اعتماد ضبط الجودة بسبب (2026-12-12): يعود المشروع إلى ضبط الجودة فيراجع مراحله ثم يعتمد من جديد</summary>
    public record ReturnStudyProjectQualityAsBranchHeadCommand(int Id, string Reason) : IRequest<StudyProjectDto>;
}
