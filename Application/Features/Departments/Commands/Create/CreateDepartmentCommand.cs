using Application.DTOs.Request.Organization;
using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Departments.Commands.Create
{
    public record CreateDepartmentCommand(CreateDepartmentRequestDto DepartmentDto)
        : IRequest<DepartmentResponseDto>;
}
