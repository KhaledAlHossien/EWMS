namespace Application.Interfaces.DeviceInventory
{
    /// <summary>موقع قريب من نقطة (تنبيه التكرار عند إضافة موقع)</summary>
    public sealed record NearbySite(int Id, string Name, double DistanceMeters);
}
