using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    public class StudyReferenceService : IStudyReferenceService
    {
        private readonly DataContext _context;

        public StudyReferenceService(DataContext context)
        {
            _context = context;
        }

        public async Task<bool> ExistsForUserAsync(int userId) =>
            await _context.StudyRequests.AnyAsync(x => x.CreatedByUserId == userId)
            || await _context.StudyAssignments.AnyAsync(x => x.CreatedByUserId == userId)
            || await _context.StudyAssignmentResponses.AnyAsync(x => x.CreatedByUserId == userId || x.ProposedManagerUserId == userId)
            || await _context.StudyDiwanTransactions.AnyAsync(x => x.CreatedByUserId == userId)
            || await _context.StudyDiwanRounds.AnyAsync(x => x.ReferredByUserId == userId || x.RevisionByUserId == userId)
            || await _context.StudyStartOrders.AnyAsync(x => x.CreatedByUserId == userId || x.ProjectManagerUserId == userId)
            || await _context.StudyProjects.AnyAsync(x => x.CreatedByUserId == userId || x.ManagerUserId == userId || x.QualityApprovedByUserId == userId
                || x.ScheduleSubmittedByUserId == userId || x.ScheduleApprovedByUserId == userId || x.ArchivedByUserId == userId || x.HandedOverByUserId == userId)
            || await _context.StudyScheduleFiles.AnyAsync(x => x.UploadedByUserId == userId)
            || await _context.StudyQualityReports.AnyAsync(x => x.UploadedByUserId == userId)
            || await _context.StudyProjectRevisions.AnyAsync(x => x.ReopenedByUserId == userId)
            || await _context.StudyEndDateChanges.AnyAsync(x => x.ChangedByUserId == userId)
            || await _context.ProjectDepartments.AnyAsync(x => x.AddedByUserId == userId)
            || await _context.ProjectMembers.AnyAsync(x => x.UserId == userId || x.AssignedByUserId == userId)
            || await _context.ProjectStages.AnyAsync(x => x.ClosedByUserId == userId)
            || await _context.StageTasks.AnyAsync(x => x.AssigneeUserId == userId || x.AssignedByUserId == userId)
            || await _context.ProjectDrawings.AnyAsync(x => x.PreparedByUserId == userId)
            || await _context.ArchitecturalVersions.AnyAsync(x => x.CreatedByUserId == userId)
            || await _context.DesignApprovals.AnyAsync(x => x.CreatedByUserId == userId)
            || await _context.StudyApprovals.AnyAsync(x => x.SignerUserId == userId)
            || await _context.StudyAttachments.AnyAsync(x => x.UploadedByUserId == userId)
            || await _context.StudyActivityLogs.AnyAsync(x => x.UserId == userId);

        public async Task<bool> ExistsForDepartmentAsync(int departmentId) =>
            await _context.StudyAssignments.AnyAsync(x => x.FollowingDepartmentId == departmentId)
            || await _context.StudyStartOrders.AnyAsync(x => x.CompetentDepartmentId == departmentId)
            || await _context.ProjectDepartments.AnyAsync(x => x.DepartmentId == departmentId)
            || await _context.ProjectStages.AnyAsync(x => x.ResponsibleDepartmentId == departmentId)
            || await _context.StageTasks.AnyAsync(x => x.DepartmentId == departmentId)
            || await _context.ProjectDrawings.AnyAsync(x => x.DepartmentId == departmentId);

        public async Task<bool> ExistsForOfficeAsync(int officeId) =>
            await _context.StageTasks.AnyAsync(x => x.OfficeId == officeId)
            || await _context.ProjectDrawings.AnyAsync(x => x.OfficeId == officeId);

        public async Task<bool> ExistsForBranchAsync(int branchId) =>
            await _context.StudyRequests.AnyAsync(x => x.BranchId == branchId)
            || await _context.StudyProjects.AnyAsync(x => x.BranchId == branchId)
            || await _context.StudyBranches.AnyAsync(x => x.BranchId == branchId);

        public async Task<bool> ExistsForSiteAsync(int siteId) =>
            await _context.StudyRequests.AnyAsync(x => x.SiteId == siteId);

        public Task<bool> FollowsLiveRegionalStudyAsync(int departmentId) =>
            _context.StudyAssignments.AnyAsync(a => a.FollowingDepartmentId == departmentId
                && a.Status != StudyDocumentStatus.Cancelled
                && a.Request.Status != StudyDocumentStatus.Cancelled
                && a.Request.StudyBranch.Track == StudyTrack.Coordination
                && !_context.StudyProjects.Any(p => p.RequestId == a.RequestId
                    && (p.Status == StudyProjectStatus.Completed || p.Status == StudyProjectStatus.Cancelled)));
    }
}
