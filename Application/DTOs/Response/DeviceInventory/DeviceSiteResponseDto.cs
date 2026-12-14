namespace Application.DTOs.Response.DeviceInventory
{
    /// <summary>تركيب جهاز في موقع — بلا كلمة السر (تُجلب منفصلة بصلاحية الإظهار)</summary>
    public class DeviceSiteResponseDto
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string DeviceModel { get; set; } = string.Empty;
        public string DeviceCategory { get; set; } = string.Empty;
        public int SiteId { get; set; }
        public string SiteName { get; set; } = string.Empty;
        public string GovernorateCode { get; set; } = string.Empty;
        public string GovernorateName { get; set; } = string.Empty;
        public string Ip { get; set; } = string.Empty;
        public string SubnetMask { get; set; } = string.Empty;
        public string Gateway { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public bool HasPassword { get; set; }
        public string Note { get; set; } = string.Empty;
        public string SN { get; set; } = string.Empty;
        public string InstallLocation { get; set; } = string.Empty;
        public string MacAddress { get; set; } = string.Empty;
        public string Port { get; set; } = string.Empty;
        public int? Vlan { get; set; }
        public string Firmware { get; set; } = string.Empty;
        public DateTime? InstallDate { get; set; }
        public DateTime? LastVerifiedAt { get; set; }
        public int Status { get; set; }
        public string StatusAr { get; set; } = string.Empty;
        /// <summary>تركيب آخر بنفس الـ IP في نفس الموقع (تنبيه فقط — قرار المستخدم 2026-09-29)</summary>
        public bool DuplicateIp { get; set; }
        /// <summary>الوحدة المالكة (قسم من أضاف التركيب وفرعه) — null للقديم غير المصنّف</summary>
        public int? BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public byte[] RowVersion { get; set; } = [];
    }
}
