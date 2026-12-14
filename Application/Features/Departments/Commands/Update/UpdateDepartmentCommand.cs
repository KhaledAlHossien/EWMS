using Application.DTOs.Request.Organization;
using Application.DTOs.Response.Organization;
using MediatR;

namespace Application.Features.Departments.Commands.Update
{
    public record UpdateDepartmentCommand(int Id, UpdateDepartmentRequestDto DepartmentDto)
        : IRequest<DepartmentResponseDto>;
}
