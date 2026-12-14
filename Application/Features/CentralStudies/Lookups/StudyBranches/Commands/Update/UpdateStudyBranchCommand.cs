using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.StudyBranches.Commands.Update
{
    /// <summary>يُعدَّل الاسم والتفعيل دائماً؛ الرمز والمسار ما لم يُستعمل الفرع في طلب؛ فرعه في النظام لا يتغير</summary>
    public record UpdateStudyBranchCommand(int Id, StudyBranchFormDto Dto) : IRequest<StudyBranchDto>;
}
