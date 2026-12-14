using Application.DTOs.Response.ToDoLists;
using MediatR;

namespace Application.Features.ToDoLists.Commands.Duplicate
{
    public record DuplicateToDoListCommand(int ListId) : IRequest<ToDoListResponseDto>;
}
