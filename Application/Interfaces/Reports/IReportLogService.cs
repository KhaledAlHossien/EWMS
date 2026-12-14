using Application.DTOs.Request.Reports;
using Application.DTOs.Response.Reports;
using Domain.Entities.Reports;

namespace Application.Interfaces.Reports
{
    public interface IReportLogService
    {
        Task AddAsync(ReportExportLog log);
        /// <summary>branchId: null = كل الفروع (نظرة المؤسسة)</summary>
        Task<(List<ReportLogDto> Items, int Total)> SearchAsync(ReportLogFilterDto filter, int? branchId, int page, int pageSize);
        Task<bool> ExistsForUserAsync(int userId);
    }
}
