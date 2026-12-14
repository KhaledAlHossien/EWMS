using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Departments.Queries.GetAll
{
    public record GetAllDepartmentsQuery : IRequest<List<DepartmentResponseDto>>;
}
