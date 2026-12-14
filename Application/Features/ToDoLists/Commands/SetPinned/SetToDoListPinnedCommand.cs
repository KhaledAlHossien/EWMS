using Application.DTOs.Response.ToDoLists;
using MediatR;

namespace Application.Features.ToDoLists.Commands.SetPinned
{
    public record SetToDoListPinnedCommand(int ListId, bool Value) : IRequest<ToDoListResponseDto>;
}
