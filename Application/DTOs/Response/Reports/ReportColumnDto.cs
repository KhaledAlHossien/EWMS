namespace Application.DTOs.Response.Reports
{
    public class ReportColumnDto
    {
        public string Key { get; set; } = string.Empty;
        public string Header { get; set; } = string.Empty;
        public string Type { get; set; } = ReportColumnType.Text;
        /// <summary>يُطبع في نسخة A4 (الأعمدة الثانوية في Excel فقط كي يتّسع الجدول للورقة)</summary>
        public bool Print { get; set; } = true;
        /// <summary>يُجمع في سطر «المجموع» أسفل الجدول</summary>
        public bool Sum { get; set; }
    }
}
