namespace Application.DTOs.Request.DeviceInventory
{
    public class InstallationRequestDto
    {
        public int DeviceId { get; set; }
        public int SiteId { get; set; }
        public string Ip { get; set; } = string.Empty;
        public string SubnetMask { get; set; } = string.Empty;
        public string Gateway { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        /// <summary>مطلوبة عند الإضافة؛ عند التعديل فارغة = تبقى كلمة السر الحالية</summary>
        public string Pass { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
        public string SN { get; set; } = string.Empty;
        public string InstallLocation { get; set; } = string.Empty;
        public string MacAddress { get; set; } = string.Empty;
        public string Port { get; set; } = string.Empty;
        public int? Vlan { get; set; }
        public string Firmware { get; set; } = string.Empty;
        public DateTime? InstallDate { get; set; }
        /// <summary>1 يعمل، 2 معطّل، 3 أُزيل</summary>
        public int Status { get; set; } = 1;
        /// <summary>
        /// القسم المالك — اختياري: فارغ = قسم من يضيف وفرعه. يُقبل لمن يملك نظرة المؤسسة (أي قسم)
        /// أو ViewBranchDevices (أقسام فرعه)، ويُتجاهل لغيرهما.
        /// </summary>
        public int? DepartmentId { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
