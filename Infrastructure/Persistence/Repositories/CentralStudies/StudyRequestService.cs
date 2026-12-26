using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    public class StudyRequestService : StudyRepositoryBase, IStudyRequestService
    {
        public StudyRequestService(DataContext context) : base(context) { }

        public async Task<StudyRequest?> GetByIdAsync(int id) =>
            await _context.StudyRequests
                .Include(r => r.Branch)
                .Include(r => r.StudyBranch)
                .Include(r => r.Site)
                .Include(r => r.CreatedBy)
                .Include(r => r.Assignment)
                .Include(r => r.Project)
                .FirstOrDefaultAsync(r => r.Id == id);

        public async Task<(List<StudyRequest> Items, int Total)> SearchAsync(
            StudyDocumentFilterDto filter, int? branchLimit, int page, int pageSize)
        {
            var query = _context.StudyRequests.AsQueryable();
            if (branchLimit != null) query = query.Where(r => r.BranchId == branchLimit);
            if (filter.BranchId is int branchId) query = query.Where(r => r.BranchId == branchId);
            if (filter.StudyBranchId is int studyBranchId) query = query.Where(r => r.StudyBranchId == studyBranchId);
            if (filter.Status is int status) query = query.Where(r => (int)r.Status == status);
            if (filter.From is DateTime from) query = query.Where(r => r.RequestDate >= from.Date);
            if (filter.To is DateTime to) query = query.Where(r => r.RequestDate <= to.Date);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(r => r.RequestNumber.Contains(text) || r.MainBeneficiary.Contains(text)
                                         || (r.SubBeneficiary != null && r.SubBeneficiary.Contains(text)));
            }

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Include(r => r.Branch).Include(r => r.StudyBranch).Include(r => r.Site).Include(r => r.CreatedBy)
                .Include(r => r.Assignment).Include(r => r.Project)
                .AsNoTracking().ToListAsync();
            return (items, total);
        }

        public async Task CancelAsync(StudyRequest request, StudyActivityLog activity, CancellationToken ct)
        {
            // القفل نفسه الذي تأخذه إعادة تفعيل مشروع الفرع الجغرافي قبل التحقق من حالة طلبه
            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            await LockRequestStatusAsync(request.Id, ct);
            if (await _context.StudyAssignments.AnyAsync(a => a.RequestId == request.Id && a.Status != StudyDocumentStatus.Cancelled, ct))
                throw new InvalidOperationException("للطلب تكليف قائم — ألغِ التكليف أولاً");
            if (await _context.StudyProjects.AnyAsync(p => p.RequestId == request.Id && p.Status != StudyProjectStatus.Cancelled, ct))
                throw new InvalidOperationException("للطلب مشروع قائم — ألغِ المشروع أولاً");

            request.Status = StudyDocumentStatus.Cancelled;
            request.UpdatedAt = DateTime.Now;
            _context.StudyActivityLogs.Add(activity);
            await SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        public async Task<bool> NumberExistsAsync(string number, int? excludeRequestId = null) =>
            await _context.StudyRequests.AnyAsync(r => !r.IsVerbal && r.RequestNumber == number && r.Id != excludeRequestId);

        public async Task<bool> ProjectCodeUsedElsewhereAsync(string code, int requestId) =>
            await _context.StudyAssignments.AnyAsync(a => a.ProjectCode == code && a.RequestId != requestId)
            || await _context.StudyProjects.AnyAsync(p => p.Code == code && p.RequestId != requestId);

        public async Task<StudyRequest> AddAsync(StudyRequest request)
        {
            _context.StudyRequests.Add(request);
            await SaveChangesAsync();
            return request;
        }

        public async Task UpdateAsync(StudyRequest request, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(request, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(StudyRequest request)
        {
            _context.StudyRequests.Remove(request);
            await SaveChangesAsync();
        }

        public async Task<List<(StudyEntityType Type, int Id)>> GetAwaitingNextStepAsync(DateTime before)
        {
            const StudyDocumentStatus approved = StudyDocumentStatus.Approved;
            const StudyDocumentStatus cancelled = StudyDocumentStatus.Cancelled;
            var requests = await _context.StudyRequests.AsNoTracking()
                .Where(r => r.Status == approved && (r.UpdatedAt ?? r.CreatedAt) < before
                            && (r.Assignment == null || r.Assignment.Status == cancelled)
                            && (r.Project == null || r.Project.Status == StudyProjectStatus.Cancelled))
                .Select(r => r.Id).ToListAsync();
            var assignments = await _context.StudyAssignments.AsNoTracking()
                .Where(a => a.Status == approved && (a.UpdatedAt ?? a.CreatedAt) < before
                            && (a.Response == null || a.Response.Status == cancelled))
                .Select(a => a.Id).ToListAsync();
            var responses = await _context.StudyAssignmentResponses.AsNoTracking()
                .Where(s => s.Status == approved && (s.UpdatedAt ?? s.CreatedAt) < before && s.StartOrder == null
                            && (s.DiwanTransaction == null || s.DiwanTransaction.Stage == StudyDiwanStage.ReadyToResend))
                .Select(s => s.Id).ToListAsync();
            var diwan = await _context.StudyDiwanTransactions.AsNoTracking()
                .Where(t => t.Stage == StudyDiwanStage.CentralApproved && t.CentralDecision == StudyDiwanDecision.Approved
                            && (t.UpdatedAt ?? t.CreatedAt) < before && t.Response.StartOrder == null
                            && t.Response.Recommendation != StudyRecommendation.NotAvailable)
                .Select(t => t.Id).ToListAsync();
            var orders = await _context.StudyStartOrders.AsNoTracking()
                .Where(o => o.Status == approved && (o.UpdatedAt ?? o.CreatedAt) < before
                            && (o.Project == null || o.Project.Status == StudyProjectStatus.Cancelled))
                .Select(o => o.Id).ToListAsync();
            return requests.Select(id => (StudyEntityType.Request, id))
                .Concat(assignments.Select(id => (StudyEntityType.Assignment, id)))
                .Concat(responses.Select(id => (StudyEntityType.Response, id)))
                .Concat(diwan.Select(id => (StudyEntityType.DiwanTransaction, id)))
                .Concat(orders.Select(id => (StudyEntityType.StartOrder, id)))
                .ToList();
        }

        public async Task<StudyChainDto> GetChainAsync(int requestId) =>
            await _context.StudyRequests.Where(r => r.Id == requestId)
                .Select(r => new StudyChainDto
                {
                    RequestId = r.Id,
                    RequestNumber = r.RequestNumber,
                    RequestStatus = (int)r.Status,
                    StudyBranchId = r.StudyBranchId,
                    StudyBranchName = r.StudyBranch.Name,
                    Track = (int)r.StudyBranch.Track,
                    AssignmentId = r.Assignment == null ? null : r.Assignment.Id,
                    AssignmentNumber = r.Assignment == null ? null : r.Assignment.AssignmentNumber,
                    AssignmentStatus = r.Assignment == null ? null : (int)r.Assignment.Status,
                    ResponseId = r.Assignment == null || r.Assignment.Response == null ? null : r.Assignment.Response.Id,
                    ResponseStatus = r.Assignment == null || r.Assignment.Response == null ? null : (int)r.Assignment.Response.Status,
                    // خطوة الديوان دائماً بعد الرد: فارغة ما لم تُنشأ المعاملة
                    DiwanId = r.Assignment == null || r.Assignment.Response == null || r.Assignment.Response.DiwanTransaction == null
                        ? null : r.Assignment.Response.DiwanTransaction.Id,
                    DiwanNumber = r.Assignment == null || r.Assignment.Response == null || r.Assignment.Response.DiwanTransaction == null
                        ? null : r.Assignment.Response.DiwanTransaction.TransactionNumber,
                    DiwanStatus = r.Assignment == null || r.Assignment.Response == null || r.Assignment.Response.DiwanTransaction == null
                        ? null : (int)r.Assignment.Response.DiwanTransaction.Status,
                    DiwanStage = r.Assignment == null || r.Assignment.Response == null || r.Assignment.Response.DiwanTransaction == null
                        ? null : (int)r.Assignment.Response.DiwanTransaction.Stage,
                    CentralDecision = r.Assignment == null || r.Assignment.Response == null || r.Assignment.Response.DiwanTransaction == null
                        ? null : (int?)r.Assignment.Response.DiwanTransaction.CentralDecision,
                    StartOrderId = r.Assignment == null || r.Assignment.Response == null || r.Assignment.Response.StartOrder == null
                        ? null : r.Assignment.Response.StartOrder.Id,
                    StartOrderNumber = r.Assignment == null || r.Assignment.Response == null || r.Assignment.Response.StartOrder == null
                        ? null : r.Assignment.Response.StartOrder.OrderNumber,
                    StartOrderStatus = r.Assignment == null || r.Assignment.Response == null || r.Assignment.Response.StartOrder == null
                        ? null : (int)r.Assignment.Response.StartOrder.Status,
                    // المشروع من الطلب مباشرة: من أمر البدء (المركزية) أو من الإحالة (فرع جغرافي)
                    ProjectId = r.Project == null ? null : r.Project.Id,
                    ProjectCode = r.Project == null ? null : r.Project.Code,
                    ProjectStatus = r.Project == null ? null : (int)r.Project.Status,
                    ProjectVersion = r.Project == null ? null : r.Project.Version,
                    // خطوة ضبط الجودة الإلزامية: لعقدتها بعد المشروع في خط الخطوات
                    ProjectQualityPhase = r.Project == null ? null : (int)r.Project.QualityPhase,
                    // أعاده ضبط الجودة = آخر إعادة بعد آخر إحالة. السبب القديم لا يُمسح (سجلّ في صفحة المشروع)، فلا يكفي
                    // وجوده: رفض تسليم المشروع بعد جولة أعادتها الجودة ثم اعتمدتها يعيد الخطوة 1 وليس إعادةً من الجودة
                    ProjectQualityReturned = r.Project != null && r.Project.QualityPhase == StudyQualityPhase.Execution
                                             && r.Project.QualityReturnedAt > r.Project.QualityReferredAt,
                    ProjectScheduleApproved = r.Project != null && r.Project.ScheduleApprovedAt != null,
                    // اعتمدته الجودة وينتظر توقيع رئيس الفرع (الخطوة 2 مع اعتماد الجودة، 2026-12-12)
                    ProjectQualityAwaitingBranchHead = r.Project != null && r.Project.QualityPhase == StudyQualityPhase.QualityControl
                                                       && r.Project.QualityApprovedAt != null,
                })
                .AsNoTracking()
                .FirstOrDefaultAsync() ?? throw new KeyNotFoundException("الطلب غير موجود");
    }
}
