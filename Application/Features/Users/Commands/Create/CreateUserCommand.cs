using Application.DTOs.Request.Identity;
using Application.DTOs.Response.Identity;
using MediatR;

namespace Application.Features.Users.Commands.Create
{
    public record CreateUserCommand(CreateUserRequestDto UserDto) : IRequest<UserResponseDto>;
}
