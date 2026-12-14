using Application.DTOs.Response.ToDoLists;
using MediatR;

namespace Application.Features.ToDoLists.Items.Commands.ClearDone
{
    public record ClearDoneToDoItemsCommand(int ListId) : IRequest<ToDoListResponseDto>;
}
