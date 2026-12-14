using Application.DTOs.Response.Identity;
using MediatR;

namespace Application.Features.Roles.Queries.GetById
{
    public record GetRoleByIdQuery(int Id) : IRequest<RoleResponseDto>;
}
