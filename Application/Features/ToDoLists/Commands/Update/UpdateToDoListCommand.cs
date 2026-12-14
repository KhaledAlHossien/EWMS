using Application.DTOs.Request.ToDoLists;
using Application.DTOs.Response.ToDoLists;
using MediatR;

namespace Application.Features.ToDoLists.Commands.Update
{
    public record UpdateToDoListCommand(int Id, ToDoListRequestDto Dto) : IRequest<ToDoListResponseDto>;
}
