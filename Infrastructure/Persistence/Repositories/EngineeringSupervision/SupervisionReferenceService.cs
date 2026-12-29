using Application.Interfaces.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionReferenceService : ISupervisionReferenceService
    {
        private readonly DataContext _context;

        public SupervisionReferenceService(DataContext context) => _context = context;

        public async Task<bool> ExistsForUserAsync(int userId) =>
            await _context.SupervisionProjects.AnyAsync(x => x.CreatedByUserId == userId || x.FollowerUserId == userId)
            || await _context.SupervisionBoqs.AnyAsync(x => x.ImportedByUserId == userId)
            || await _context.SupervisionContracts.AnyAsync(x => x.CreatedByUserId == userId)
            || await _context.SupervisionContractors.AnyAsync(x => x.CreatedByUserId == userId)
            || await _context.SupervisionGuarantees.AnyAsync(x => x.CreatedByUserId == userId || x.DecidedByUserId == userId)
            || await _context.SupervisionDocuments.AnyAsync(x => x.CreatedByUserId == userId)
            || await _context.SupervisionVisits.AnyAsync(x => x.EnteredByUserId == userId)
            || await _context.SupervisionApprovals.AnyAsync(x => x.UserId == userId)
            || await _context.SupervisionCommitteeMembers.AnyAsync(x => x.UserId == userId)
            || await _context.SupervisionTenders.AnyAsync(x => x.CreatedByUserId == userId)
            || await _context.SupervisionBids.AnyAsync(x => x.ReceivedByUserId == userId)
            || await _context.SupervisionComplaints.AnyAsync(x => x.CreatedByUserId == userId || x.DecidedByUserId == userId)
            || await _context.SupervisionSettings.AnyAsync(x => x.UpdatedByUserId == userId)
            || await _context.SupervisionAttachments.AnyAsync(x => x.UploadedByUserId == userId)
            || await _context.SupervisionActivityLogs.AnyAsync(x => x.UserId == userId);

        public async Task<bool> ExistsForBranchAsync(int branchId) =>
            await _context.SupervisionProjects.AnyAsync(x => x.BranchId == branchId)
            || await _context.SupervisionDocuments.AnyAsync(x => x.BranchId == branchId)
            || await _context.SupervisionExecutingBranches.AnyAsync(x => x.BranchId == branchId)
            || await _context.SupervisionSettings.AnyAsync(x => x.BranchId == branchId)
            || await _context.SupervisionActivityLogs.AnyAsync(x => x.BranchId == branchId);

        public Task<bool> ExistsForSiteAsync(int siteId) => _context.SupervisionProjects.AnyAsync(x => x.SiteId == siteId);

        public Task<bool> ExistsForStudyProjectAsync(int studyProjectId) =>
            _context.SupervisionProjects.AnyAsync(x => x.StudyProjectId == studyProjectId);
    }
}
