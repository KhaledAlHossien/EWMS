using Application.DTOs.Response.Reports;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>عمود مع قيمته من الصف، فلا ينزلق عنوان عن قيمته</summary>
    /// <param name="When">false = لا يظهر: لا صلاحية لرؤيته، أو لا داعي له (اسم الفرع لمن يرى فرعاً واحداً)</param>
    public sealed record SupervisionReportColumn<T>(ReportColumnDto Column, Func<T, object?> Value, bool When = true);
}
