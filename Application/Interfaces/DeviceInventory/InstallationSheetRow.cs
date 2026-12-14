namespace Application.Interfaces.DeviceInventory
{
    /// <summary>سطر من ملف استيراد التركيبات (النصوص كما في الخلايا)</summary>
    public sealed class InstallationSheetRow
    {
        public int Row { get; set; }
        public string Site { get; set; } = "";
        public string Device { get; set; } = "";
        public string Model { get; set; } = "";
        public string Category { get; set; } = "";
        public string Manufacturer { get; set; } = "";
        public string SN { get; set; } = "";
        public string InstallLocation { get; set; } = "";
        public string Ip { get; set; } = "";
        public string SubnetMask { get; set; } = "";
        public string Gateway { get; set; } = "";
        public string MacAddress { get; set; } = "";
        public string Port { get; set; } = "";
        public string Vlan { get; set; } = "";
        public string UserName { get; set; } = "";
        public string Pass { get; set; } = "";
        public string Firmware { get; set; } = "";
        public string InstallDate { get; set; } = "";
        public string Status { get; set; } = "";
        public string Note { get; set; } = "";
    }
}
