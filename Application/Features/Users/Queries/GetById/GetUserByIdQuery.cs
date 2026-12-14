using Application.DTOs.Response.Identity;
using MediatR;

namespace Application.Features.Users.Queries.GetById
{
    public record GetUserByIdQuery(int Id) : IRequest<UserResponseDto>;
}
