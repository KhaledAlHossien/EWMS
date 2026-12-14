using Application.Common;
using Application.DTOs.Response.Reports;

namespace Application.Interfaces.Reports
{
    /// <summary>
    /// تقرير في «مركز التقارير» (2026-10-12): عنوانه وصلاحية سحبه وفلاتره (خياراتها ضمن حدود المستخدم) وأعمدته،
    /// ويقرأ صفوفه من جداول ميزته ضمن الحد نفسه الذي تطبّقه صفحتها — فلا يرى أحد في التقرير أكثر مما يراه في الصفحة.
    /// تقرير جديد = صنف واحد يُسجَّل في AddInfrastructureRigstrationServices + صلاحية سحب في AppPermissions.
    /// </summary>
    public interface IReport
    {
        string Key { get; }
        string Title { get; }
        string Group { get; }
        string Description { get; }
        /// <summary>صلاحية السحب (معاينة، Excel، طباعة) — حدّها مكتوب في وصفها</summary>
        string Permission { get; }
        /// <summary>طباعة بالعرض للجداول العريضة</summary>
        bool Landscape { get; }

        Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct);
        Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct);
    }
}
