using Domain.Entities.DeviceInventory;

namespace Application.Interfaces.DeviceInventory
{
    /// <summary>تركيب مع علامة تكرار الـ IP في موقعه</summary>
    public sealed record InstallationRow(DeviceSite Installation, bool DuplicateIp);
}
