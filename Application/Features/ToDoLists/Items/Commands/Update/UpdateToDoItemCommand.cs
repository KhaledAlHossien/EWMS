using Application.DTOs.Request.ToDoLists;
using Application.DTOs.Response.ToDoLists;
using MediatR;

namespace Application.Features.ToDoLists.Items.Commands.Update
{
    public record UpdateToDoItemCommand(int ItemId, UpdateToDoItemRequestDto Dto) : IRequest<ToDoListResponseDto>;
}
