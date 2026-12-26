using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.Reopen
{
    /// <summary>
    /// إعادة فتح مشروع مسلَّم كإصدار جديد (قرار المستخدم 2026-12-20): يعود جارياً إلى مراحل العمل للأقسام المشاركة ثم ضبط الجودة،
    /// ويكتمل من جديد بتوقيع رئيس الفرع على اعتماد الجودة — بلا سلسلة المستندات قبله ولا الجدول الزمني والطباعة والأرشفة والتسليم بعده
    /// </summary>
    public record ReopenStudyProjectCommand(int Id, StudyProjectReopenDto Dto) : IRequest<StudyProjectDto>;
}
