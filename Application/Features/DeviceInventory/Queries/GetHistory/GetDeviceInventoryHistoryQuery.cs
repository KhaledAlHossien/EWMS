using Application.DTOs.Response.Common;
using Application.DTOs.Response.DeviceInventory;
using Domain.Enums.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Queries.GetHistory
{
    public record GetDeviceInventoryHistoryQuery(DeviceInventoryEntity Type, int Id, int Page, int PageSize) : IRequest<PagedResultDto<DeviceInventoryLogDto>>;
}
