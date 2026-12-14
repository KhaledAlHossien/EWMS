using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.DeviceCompanies.Commands.Create
{
    public record CreateDeviceCompanyCommand(DeviceCompanyRequestDto Dto) : IRequest<DeviceCompanyResponseDto>;
}
