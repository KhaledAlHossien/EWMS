using Application.DTOs.Request.DeviceInventory;
using MediatR;

namespace Application.Features.DeviceInventory.Installations.Queries.Export
{
    public record ExportInstallationsQuery(InstallationFilterDto Filter) : IRequest<byte[]>;
}
