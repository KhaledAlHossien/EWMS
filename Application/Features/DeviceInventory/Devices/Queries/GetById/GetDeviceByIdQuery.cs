using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Devices.Queries.GetById
{
    public record GetDeviceByIdQuery(int Id) : IRequest<DeviceResponseDto>;
}
