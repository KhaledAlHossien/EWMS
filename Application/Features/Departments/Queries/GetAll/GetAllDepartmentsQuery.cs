using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Departments.Queries.GetAll
{
    /// <param name="Kinds">أنواع مفصولة بفاصلة مثل «2,3»، و0 = العام؛ فارغ = كل الأقسام (DepartmentKinds.ParseFilter)</param>
    public record GetAllDepartmentsQuery(string? Kinds = null) : IRequest<List<DepartmentResponseDto>>;
}
