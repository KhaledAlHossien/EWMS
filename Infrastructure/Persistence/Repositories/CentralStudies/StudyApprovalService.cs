using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    public class StudyApprovalService : StudyRepositoryBase, IStudyApprovalService
    {
        public StudyApprovalService(DataContext context) : base(context) { }

        private IQueryable<StudyApproval> ForOwner(StudyEntityType ownerType, int ownerId) => ownerType switch
        {
            StudyEntityType.Assignment => _context.StudyApprovals.Where(a => a.AssignmentId == ownerId),
            StudyEntityType.Response => _context.StudyApprovals.Where(a => a.ResponseId == ownerId),
            StudyEntityType.StartOrder => _context.StudyApprovals.Where(a => a.StartOrderId == ownerId),
            StudyEntityType.DesignApproval => _context.StudyApprovals.Where(a => a.DesignApprovalId == ownerId),
            StudyEntityType.Project => _context.StudyApprovals.Where(a => a.ProjectId == ownerId),
            StudyEntityType.DiwanTransaction => _context.StudyApprovals.Where(a => a.DiwanTransactionId == ownerId),
            StudyEntityType.ExecutionSchedule => _context.StudyApprovals.Where(a => a.ScheduleProjectId == ownerId),
            StudyEntityType.QualityApproval => _context.StudyApprovals.Where(a => a.QualityProjectId == ownerId),
            _ => _context.StudyApprovals.Where(a => false)
        };

        /// <summary>السطر مع مستنده حتى الفرع والقسم المعني بالصفة</summary>
        private IQueryable<StudyApproval> WithOwners() => _context.StudyApprovals
            .Include(a => a.Signer)
            .Include(a => a.Assignment).ThenInclude(x => x!.Request).ThenInclude(r => r.Branch)
            .Include(a => a.Response).ThenInclude(x => x!.Assignment).ThenInclude(x => x.Request).ThenInclude(r => r.Branch)
            // معاملة ديوان الرد: اعتماد الرد المعدّل بعد رفض مركزي ينقلها إلى «جاهزة لإعادة الإرسال»
            .Include(a => a.Response).ThenInclude(x => x!.DiwanTransaction)
            .Include(a => a.StartOrder).ThenInclude(x => x!.Response).ThenInclude(x => x.Assignment).ThenInclude(x => x.Request).ThenInclude(r => r.Branch)
            // المشروع يحمل رقم طلبه (RequestId) فلا حاجة إلى سلسلة أمر البدء (مشروع الفرع الجغرافي بلا أمر بدء)
            .Include(a => a.DesignApproval).ThenInclude(x => x!.Version).ThenInclude(v => v.Drawing).ThenInclude(d => d.Project).ThenInclude(p => p.Branch)
            .Include(a => a.Project).ThenInclude(p => p!.Branch)
            .Include(a => a.ScheduleProject).ThenInclude(p => p!.Branch)
            .Include(a => a.QualityProject).ThenInclude(p => p!.Branch)
            .Include(a => a.DiwanTransaction).ThenInclude(x => x!.Response).ThenInclude(x => x.Assignment).ThenInclude(x => x.Request).ThenInclude(r => r.Branch)
            .AsSplitQuery();

        public async Task<List<StudyApproval>> GetForOwnerAsync(StudyEntityType ownerType, int ownerId) =>
            await ForOwner(ownerType, ownerId).Include(a => a.Signer)
                .OrderBy(a => a.SortOrder).AsNoTracking().ToListAsync();

        public async Task<List<StudyApproval>> GetTrackedForOwnerAsync(StudyEntityType ownerType, int ownerId) =>
            await ForOwner(ownerType, ownerId).OrderBy(a => a.SortOrder).ToListAsync();

        public async Task<StudyApproval?> GetWithOwnerAsync(int id) =>
            await WithOwners().FirstOrDefaultAsync(a => a.Id == id);

        public async Task<List<StudyApproval>> GetPendingAsync(IReadOnlyCollection<StudySignerRole> roles)
        {
            var list = roles.ToList();
            return await WithOwners().Where(a => a.Decision == StudyDecision.Pending && list.Contains(a.SignerRole))
                .OrderBy(a => a.Id).AsNoTracking().ToListAsync();
        }

        public async Task ReplaceForOwnerAsync(StudyEntityType ownerType, int ownerId, List<StudyApproval> rows)
        {
            var existing = await ForOwner(ownerType, ownerId).ToListAsync();
            _context.StudyApprovals.RemoveRange(existing);
            _context.StudyApprovals.AddRange(rows);
        }

        public void Add(StudyApproval row) => _context.StudyApprovals.Add(row);

        public Task SaveAsync() => SaveChangesAsync();
    }
}
