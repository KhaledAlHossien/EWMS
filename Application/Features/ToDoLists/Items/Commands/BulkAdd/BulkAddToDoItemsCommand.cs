using Application.DTOs.Response.ToDoLists;
using MediatR;

namespace Application.Features.ToDoLists.Items.Commands.BulkAdd
{
    public record BulkAddToDoItemsCommand(int ListId, List<string> Titles) : IRequest<ToDoListResponseDto>;
}
