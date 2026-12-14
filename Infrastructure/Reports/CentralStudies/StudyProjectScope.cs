using Application.Common;
using Application.Features.CentralStudies;
using Application.Interfaces.Reports;
using Domain.Entities.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using static Infrastructure.Reports.CentralStudies.StudyReportData;

namespace Infrastructure.Reports.CentralStudies
{
    /// <summary>
    /// حدّ تقارير المشاريع = حدّ رؤية المشروع كاملاً (ProjectScope.Full): مشاريع فرعه لمن يملك ViewFullStudyProject (ومدير النظام)،
    /// وإلا المشاريع التي يديرها فقط. تقرير المراحل يضيف مراحل قسمه لمن يملك ViewDepartmentStudyTasks.
    /// </summary>
    internal static class StudyProjectScope
    {
        public static bool SeesAll(Viewer viewer) => viewer.IsSuperAdmin || viewer.Has(StudyPermissions.ViewFullProject);

        public static IQueryable<StudyProject> Projects(DataContext db, Viewer viewer)
        {
            var limit = Limit(viewer);
            var all = SeesAll(viewer);
            var me = viewer.Id;
            return db.StudyProjects.AsNoTracking()
                .Where(p => (limit == null || p.BranchId == limit) && (all || p.ManagerUserId == me));
        }

        public static IQueryable<StudyProject> Filter(IQueryable<StudyProject> query, ReportFilterValues f)
        {
            if (f.Int("branch") is int branch) query = query.Where(p => p.BranchId == branch);
            if (f.Int(StudyBranchKey) is int studyBranch) query = query.Where(p => p.Request.StudyBranchId == studyBranch);
            if (f.Text(Governorate) is string governorate) query = query.Where(p => p.Request.GovernorateCode == governorate);
            if (f.Int(WorkType) is int workType) query = query.Where(p => (int)p.Request.WorkType == workType);
            return query;
        }
    }
}
