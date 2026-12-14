namespace Application.DTOs.Response.DeviceInventory
{
    // ==================== توثيق الأجهزة ====================

    public class SiteResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string GovernorateCode { get; set; } = string.Empty;
        public string GovernorateName { get; set; } = string.Empty;
        public string ContactName { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public string ResponsibleParty { get; set; } = string.Empty;
        /// <summary>كل التركيبات، والتي حالتها «يعمل» — بدل تحميل التركيبات لعدّها</summary>
        public int InstallationsCount { get; set; }
        public int ActiveInstallationsCount { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
