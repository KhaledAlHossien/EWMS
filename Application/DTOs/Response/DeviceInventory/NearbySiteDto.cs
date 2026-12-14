namespace Application.DTOs.Response.DeviceInventory
{
    /// <summary>موقع قريب من النقطة المختارة (تنبيه قبل إضافة موقع مكرر)</summary>
    public class NearbySiteDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public double DistanceMeters { get; set; }
    }
}
