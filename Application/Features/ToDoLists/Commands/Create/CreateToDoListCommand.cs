using Application.DTOs.Request.ToDoLists;
using Application.DTOs.Response.ToDoLists;
using MediatR;

namespace Application.Features.ToDoLists.Commands.Create
{
    public record CreateToDoListCommand(ToDoListRequestDto Dto) : IRequest<ToDoListResponseDto>;
}
