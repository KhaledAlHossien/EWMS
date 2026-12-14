namespace Application.DTOs.Response.DeviceInventory
{
    /// <summary>تقرير استيراد ملف Excel (معاينة أو تنفيذ)</summary>
    public class InstallationImportReportDto
    {
        public bool DryRun { get; set; }
        public int Total { get; set; }
        public int Valid { get; set; }
        public int Imported { get; set; }
        /// <summary>أجهزة الكتالوج التي أُنشئت (أو ستُنشأ في المعاينة)</summary>
        public List<string> NewDevices { get; set; } = [];
        public List<InstallationImportRowDto> Rows { get; set; } = [];
    }
}
