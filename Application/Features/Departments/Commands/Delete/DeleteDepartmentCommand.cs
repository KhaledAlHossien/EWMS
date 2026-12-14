using MediatR;

namespace Application.Features.Departments.Commands.Delete
{
    public record DeleteDepartmentCommand(int Id) : IRequest<bool>;
}
