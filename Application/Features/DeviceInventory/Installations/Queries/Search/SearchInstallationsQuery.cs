using Application.DTOs.Request.DeviceInventory;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Installations.Queries.Search
{
    public record SearchInstallationsQuery(InstallationFilterDto Filter) : IRequest<PagedResultDto<DeviceSiteResponseDto>>;
}
