namespace Domain.Entities.Maintenance
{
    public class SparePartDeviceType
    {
        public int SparePartId { get; set; }
        public SparePart SparePart { get; set; } = null!;
        public int DeviceTypeId { get; set; }
        public DeviceType DeviceType { get; set; } = null!;
    }
}
