using Application.DTOs.Request.Identity;
using Application.DTOs.Response.Identity;
using MediatR;

namespace Application.Features.Users.Commands.Update
{
    public record UpdateUserCommand(int Id, UpdateUserRequestDto UserDto) : IRequest<UserResponseDto>;
}
