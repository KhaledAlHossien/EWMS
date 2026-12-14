using Application.DTOs.Response.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Installations.Queries.GetById
{
    public record GetInstallationByIdQuery(int Id) : IRequest<DeviceSiteResponseDto>;
}
