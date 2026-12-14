using Application.DTOs.Response.Identity;
using MediatR;

namespace Application.Features.Users.Queries.GetByDepartment
{
    public record GetUsersByDepartmentQuery(int DepartmentId) : IRequest<List<UserResponseDto>>;
}
