using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Departments.Queries.GetById
{
    public record GetDepartmentByIdQuery(int Id) : IRequest<DepartmentResponseDto>;
}
