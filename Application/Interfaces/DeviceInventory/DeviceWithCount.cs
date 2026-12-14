using Domain.Entities.DeviceInventory;

namespace Application.Interfaces.DeviceInventory
{
    public sealed record DeviceWithCount(Device Device, int Installations);
}
