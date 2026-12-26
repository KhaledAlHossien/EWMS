using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Queries.GetAll
{
    /// <param name="BranchId">لنظرة المؤسسة: قائمة فرع إشراف بعينه</param>
    /// <param name="ActiveOnly">للاختيار في نموذج المشروع</param>
    public record GetSupervisionExecutingBranchesQuery(int? BranchId, bool ActiveOnly) : IRequest<List<SupervisionExecutingBranchDto>>;
}
