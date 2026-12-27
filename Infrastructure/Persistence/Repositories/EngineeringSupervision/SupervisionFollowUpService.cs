using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    /// <summary>
    /// استعلام مسطّح لكل جدول بلا ترتيب، والأحدث يُختار في الذاكرة. استعلام واحد فيه عدة «آخر سجل» يطلب ميغابايتاً لكل فرز
    /// (9.3 على بيانات قليلة)، فيتجاوز حدّ LocalDB وينتظر ثواني في كل قائمة.
    /// </summary>
    public class SupervisionFollowUpService : SupervisionRepositoryBase, ISupervisionFollowUpService
    {
        public SupervisionFollowUpService(DataContext context) : base(context) { }

        public Task<List<SupervisionContractFollowUpRow>> GetForContractsAsync(IReadOnlyCollection<int> contractIds, DateTime now) =>
            RowsAsync(_context.SupervisionContracts.Where(c => contractIds.Contains(c.Id)), now);

        public Task<List<SupervisionContractFollowUpRow>> GetForProjectsAsync(IReadOnlyCollection<int> projectIds, DateTime now) =>
            RowsAsync(_context.SupervisionContracts.Where(c => projectIds.Contains(c.ProjectId)), now);

        private async Task<List<SupervisionContractFollowUpRow>> RowsAsync(IQueryable<SupervisionContract> query, DateTime now)
        {
            var today = now.Date;
            var contracts = await query.AsNoTracking().Select(c => new
            {
                c.Id,
                c.ProjectId,
                c.Status,
                c.Currency,
                c.UsdToSypRate,
                c.Value,
                c.CommencementDate,
                c.DurationDays,
                c.ActualEndDate
            }).ToListAsync();
            if (contracts.Count == 0) return [];

            var ids = query.Select(c => (int?)c.Id);
            var reports = (await _context.SupervisionQuantityReports.AsNoTracking()
                    .Where(r => r.Document.Kind == SupervisionDocumentKind.QuantityReport && r.Document.Status == SupervisionDocumentStatus.Archived
                        && ids.Contains(r.Document.ContractId))
                    .Select(r => new { r.Document.ContractId, r.DocumentId, r.PeriodTo, r.ProgressPercent, r.MeasuredPercent, r.ExecutedValue })
                    .ToListAsync())
                .OrderByDescending(r => r.PeriodTo).ThenByDescending(r => r.DocumentId).ToLookup(r => r.ContractId);
            var visits = (await _context.SupervisionVisits.AsNoTracking()
                    .Where(v => v.Document.Kind == SupervisionDocumentKind.FieldVisit && v.Document.Status != SupervisionDocumentStatus.Cancelled
                        && ids.Contains(v.Document.ContractId))
                    .Select(v => new { v.Document.ContractId, v.DocumentId, v.Document.Status, v.PlannedAt, v.VisitedAt, v.EnteredAt, v.WorkProgressPercent, v.NextVisitDate })
                    .ToListAsync())
                .OrderByDescending(v => v.VisitedAt).ThenByDescending(v => v.DocumentId).ToLookup(v => v.ContractId);
            var findings = await _context.SupervisionFindings.AsNoTracking()
                .Where(f => f.Status == SupervisionFindingStatus.Open && query.Select(c => c.Id).Contains(f.ContractId))
                .GroupBy(f => f.ContractId)
                .Select(g => new
                {
                    ContractId = g.Key,
                    Open = g.Count(),
                    Overdue = g.Count(f => f.DueDate < today),
                    Urgent = g.Count(f => f.Priority == SupervisionFindingPriority.Urgent)
                })
                .ToDictionaryAsync(f => f.ContractId);

            return contracts.Select(c =>
            {
                var measured = reports[c.Id].FirstOrDefault(r => r.MeasuredPercent != null);
                var written = reports[c.Id].FirstOrDefault(r => r.ProgressPercent != null);
                var made = visits[c.Id].Where(v => v.VisitedAt != null).ToList();
                var visited = made.FirstOrDefault(v => v.WorkProgressPercent != null);
                var awaited = visits[c.Id].Where(v => v.EnteredAt == null && v.Status == SupervisionDocumentStatus.Draft).ToList();
                var open = findings.GetValueOrDefault(c.Id);
                return new SupervisionContractFollowUpRow
                {
                    ContractId = c.Id,
                    ProjectId = c.ProjectId,
                    Status = c.Status,
                    Currency = c.Currency,
                    UsdToSypRate = c.UsdToSypRate,
                    Value = c.Value,
                    CommencementDate = c.CommencementDate,
                    DurationDays = c.DurationDays,
                    ActualEndDate = c.ActualEndDate,
                    Measured = measured == null ? null : new(measured.MeasuredPercent!.Value, measured.PeriodTo, measured.ExecutedValue),
                    Written = written == null ? null : new(written.ProgressPercent!.Value, written.PeriodTo),
                    Visited = visited == null ? null : new(visited.WorkProgressPercent!.Value, visited.VisitedAt!.Value),
                    LastVisitAt = made.FirstOrDefault()?.VisitedAt,
                    NextVisitDate = made.FirstOrDefault()?.NextVisitDate,
                    PlannedVisitAt = awaited.Where(v => v.PlannedAt > now).Min(v => (DateTime?)v.PlannedAt),
                    VisitsAwaitingResults = awaited.Count(v => v.PlannedAt <= now),
                    OpenFindings = open?.Open ?? 0,
                    OverdueFindings = open?.Overdue ?? 0,
                    UrgentFindings = open?.Urgent ?? 0
                };
            }).ToList();
        }
    }
}
