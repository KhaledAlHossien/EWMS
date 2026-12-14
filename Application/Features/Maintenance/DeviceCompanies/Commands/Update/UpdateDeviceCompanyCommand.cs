using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Maintenance;
using MediatR;

namespace Application.Features.Maintenance.DeviceCompanies.Commands.Update
{
    public record UpdateDeviceCompanyCommand(int Id, DeviceCompanyRequestDto Dto) : IRequest<DeviceCompanyResponseDto>;
}
