namespace Domain.Entities.Maintenance
{
    public class SparePartDeviceCompany
    {
        public int SparePartId { get; set; }
        public SparePart SparePart { get; set; } = null!;
        public int DeviceCompanyId { get; set; }
        public DeviceCompany DeviceCompany { get; set; } = null!;
    }
}
