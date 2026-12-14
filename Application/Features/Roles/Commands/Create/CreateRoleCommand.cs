using Application.DTOs.Request.Identity;
using Application.DTOs.Response.Identity;
using MediatR;

namespace Application.Features.Roles.Commands.Create
{
    public record CreateRoleCommand(CreateRoleRequestDto RoleDto) : IRequest<RoleResponseDto>;
}
