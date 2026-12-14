namespace Application.DTOs.Response.Reports
{
    public class ReportTableDto
    {
        public List<ReportColumnDto> Columns { get; set; } = [];
        /// <summary>كل صف قيم بترتيب الأعمدة (نص، رقم، تاريخ، أو null)</summary>
        public List<object?[]> Rows { get; set; } = [];
        /// <summary>عدد الصفوف المطابقة كلها (قد يزيد على المرسَل في المعاينة)</summary>
        public int Total { get; set; }
    }
}
