using Application.DTOs.Request.Identity;
using Application.DTOs.Response.Identity;
using MediatR;

namespace Application.Features.Roles.Commands.Update
{
    public record UpdateRoleCommand(int Id, UpdateRoleRequestDto RoleDto) : IRequest<RoleResponseDto>;
}
