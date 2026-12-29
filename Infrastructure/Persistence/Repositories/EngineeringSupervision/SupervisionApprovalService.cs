using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionApprovalService : SupervisionRepositoryBase, ISupervisionApprovalService
    {
        public SupervisionApprovalService(DataContext context) : base(context) { }

        public Task<int?> GetDocumentIdAsync(int approvalId) =>
            _context.SupervisionApprovals.Where(a => a.Id == approvalId && a.Kind != SupervisionApprovalKind.PaperName)
                .Select(a => (int?)a.DocumentId).FirstOrDefaultAsync();

        public Task<List<SupervisionSignatureDto>> GetForDocumentAsync(int documentId) =>
            _context.SupervisionApprovals.AsNoTracking().Where(a => a.DocumentId == documentId && a.Kind != SupervisionApprovalKind.PaperName)
                .Select(a => new SupervisionSignatureDto
                {
                    Id = a.Id,
                    Kind = (int)a.Kind,
                    Role = (int?)a.Role,
                    Step = a.SortOrder,
                    UserId = a.UserId,
                    SignerName = a.User == null ? null : a.User.FullName,
                    JobTitle = a.Title,
                    Decision = (int)a.Decision!,
                    DecidedAt = a.DecidedAt,
                    Note = a.Note,
                    DeductionAmount = a.DeductionAmount,
                    HasSignature = a.SignatureId != null
                }).ToListAsync();

        public Task<Dictionary<int, string>> GetImagesAsync(int documentId) =>
            _context.SupervisionApprovals.AsNoTracking().Where(a => a.DocumentId == documentId && a.SignatureId != null)
                .Select(a => new { a.Id, a.Signature!.Image }).ToDictionaryAsync(a => a.Id, a => a.Image);

        public async Task<(List<SupervisionPendingApprovalDto> Items, int Total)> GetPendingAsync(int viewerId, bool asMember,
            IReadOnlyCollection<SupervisionSignerRole> roles, int? branchLimit, int page, int pageSize)
        {
            var query = _context.SupervisionApprovals.AsNoTracking().Where(a => a.Decision == SupervisionApprovalDecision.Pending
                && a.Document.Status == SupervisionDocumentStatus.PendingSignatures
                && (a.Document.ProjectId == null || a.Document.Project!.Status == SupervisionProjectStatus.Running || a.Document.Project.Status == SupervisionProjectStatus.Suspended)
                && ((asMember && a.Kind == SupervisionApprovalKind.Membership && a.UserId == viewerId)
                    || (a.Kind == SupervisionApprovalKind.Position && a.Role != null && roles.Contains(a.Role.Value)))
                && !a.Document.Approvals.Any(b => b.Decision == SupervisionApprovalDecision.Pending && b.SortOrder < a.SortOrder));
            if (branchLimit is int branch) query = query.Where(a => a.Document.BranchId == branch);

            var total = await query.CountAsync();
            if (total == 0) return ([], 0);
            // الترتيب على رقم التوقيع وتاريخ انتظاره وحدهما، ثم تفاصيل الصفحة بأرقامها: لا تُفرز أسطر عريضة
            var waiting = await query.Select(a => new
            {
                a.Id,
                Since = a.Document.Approvals.Where(b => b.SortOrder < a.SortOrder).Max(b => b.DecidedAt) ?? a.Document.SubmittedAt ?? a.Document.CreatedAt
            }).OrderBy(a => a.Since).ThenBy(a => a.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            var ids = waiting.Select(a => a.Id).ToList();
            var items = await _context.SupervisionApprovals.AsNoTracking().Where(a => ids.Contains(a.Id)).Select(a => new SupervisionPendingApprovalDto
            {
                Id = a.Id,
                SignatureKind = (int)a.Kind,
                Role = (int?)a.Role,
                Title = a.Title,
                DocumentId = a.DocumentId,
                DocumentKind = (int)a.Document.Kind,
                DocumentNumber = a.Document.Number,
                DocumentDate = a.Document.DocumentDate,
                ProjectId = a.Document.ProjectId,
                ProjectCode = a.Document.Project == null ? null : a.Document.Project.Code,
                ProjectName = a.Document.Project == null ? null : a.Document.Project.Name,
                TenderId = a.Document.TenderId,
                TenderNumber = a.Document.Tender == null ? null : a.Document.Tender.Number,
                TenderTitle = a.Document.Tender == null ? null : a.Document.Tender.Title,
                ContractId = a.Document.ContractId,
                ContractNumber = a.Document.Contract == null ? null : a.Document.Contract.Number,
                ContractTitle = a.Document.Contract == null ? null : a.Document.Contract.Title,
                ContractorName = a.Document.Contract == null ? null : a.Document.Contract.Contractor.Name
            }).ToDictionaryAsync(a => a.Id);
            foreach (var row in waiting)
                if (items.TryGetValue(row.Id, out var item)) item.WaitingSince = row.Since;
            return (ids.Where(items.ContainsKey).Select(id => items[id]).ToList(), total);
        }
    }
}
