using Application.DTOs.Response;
using Application.Features.Dashboard;
using Domain.Entities.CentralStudiesBranch;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories
{
    // ════════════════════ لوحة مؤشرات الدراسات ════════════════════
    public partial class DashboardService
    {
        private const string WholeOrganization = "كل المؤسسة";

        public async Task<StudyDashboardDto> GetStudiesAsync(int? branchLimit, CancellationToken ct)
        {
            // الدراسة = طلب غير مسودة؛ حقول قليلة بلا Include ثم تُصنَّف في الذاكرة
            var studies = await _context.StudyRequests.AsNoTracking()
                .Where(r => (branchLimit == null || r.BranchId == branchLimit) && r.Status != StudyDocumentStatus.Draft)
                .Select(r => new
                {
                    r.StudyBranchId,
                    Request = r.Status,
                    Assignment = r.Assignment != null ? (StudyDocumentStatus?)r.Assignment.Status : null,
                    Response = r.Assignment != null && r.Assignment.Response != null
                        ? (StudyDocumentStatus?)r.Assignment.Response.Status : null,
                    Diwan = r.Assignment != null && r.Assignment.Response != null && r.Assignment.Response.DiwanTransaction != null
                        ? (StudyDocumentStatus?)r.Assignment.Response.DiwanTransaction.Status : null,
                    StartOrder = r.Assignment != null && r.Assignment.Response != null && r.Assignment.Response.StartOrder != null
                        ? (StudyDocumentStatus?)r.Assignment.Response.StartOrder.Status : null,
                    Project = r.Project != null ? (StudyProjectStatus?)r.Project.Status : null,
                    CostsInUsd = r.Assignment != null && r.Assignment.Response != null && r.Assignment.Response.CostsInUsd,
                    Rate = r.Assignment != null && r.Assignment.Response != null ? r.Assignment.Response.UsdToSypRate : null,
                    TableTotal = r.Assignment!.Response!.CostItems.Sum(c => (decimal?)(c.Quantity * c.UnitPrice * c.Repetitions))
                })
                .ToListAsync(ct);

            var classified = studies
                .Select(s => new
                {
                    Study = s,
                    Stage = StudyDashboardStages.Of(s.Request, s.Assignment, s.Response, s.Diwan, s.StartOrder, s.Project)
                })
                .ToList();
            var byBranch = classified.ToLookup(x => x.Study.StudyBranchId);

            // الأفرع الفعالة كلها (ولو بلا دراسات)، ومعها الموقوف الذي له دراسات حتى يطابق مجموع الأفرع الإجمالي
            var withStudies = byBranch.Select(g => g.Key).ToList();
            var studyBranches = await _context.StudyBranches.AsNoTracking()
                .Where(b => (branchLimit == null || b.BranchId == branchLimit) && (b.IsActive || withStudies.Contains(b.Id)))
                .OrderBy(b => b.Code).ThenBy(b => b.BranchId)
                .Select(b => new { b.Id, b.Name, b.Code, b.BranchId, BranchName = b.Branch.Name })
                .ToListAsync(ct);
            // أسماء أفرع الدراسة تتكرر بين فروع النظام (نظرة المؤسسة)
            var severalBranches = studyBranches.Select(b => b.BranchId).Distinct().Count() > 1;

            return new StudyDashboardDto
            {
                BranchName = branchLimit == null
                    ? WholeOrganization
                    : await _context.Branches.AsNoTracking().Where(b => b.Id == branchLimit).Select(b => b.Name).FirstOrDefaultAsync(ct) ?? string.Empty,
                Total = classified.Count,
                Counts = Count(classified.Select(x => x.Stage)),
                ByStudyBranch = studyBranches.Select(b =>
                {
                    var rows = byBranch[b.Id].ToList();
                    var costed = rows
                        .Where(x => x.Stage != StudyDashboardStage.Cancelled && x.Study.Response == StudyDocumentStatus.Approved)
                        .Select(x => x.Study)
                        .ToList();
                    return new StudyBranchIndicatorsDto
                    {
                        StudyBranchId = b.Id,
                        Name = severalBranches ? $"{b.Name} — {b.BranchName}" : b.Name,
                        Code = b.Code,
                        Total = rows.Count,
                        Counts = Count(rows.Select(x => x.Stage)),
                        // قاعدة تقرير التكاليف نفسها (StudyCostsReport)
                        EstimatedCostSyp = Math.Round(costed.Sum(s => !s.CostsInUsd ? s.TableTotal ?? 0m : (s.TableTotal ?? 0m) * (s.Rate ?? 0m)), 2),
                        UnconvertedCostCount = costed.Count(s => s.CostsInUsd && s.Rate == null)
                    };
                }).ToList(),
                GeneratedAt = DateTime.UtcNow
            };
        }

        private static StudyStageCountsDto Count(IEnumerable<StudyDashboardStage> stages)
        {
            var counts = stages.CountBy(s => s).ToDictionary();
            return new StudyStageCountsDto
            {
                AwaitingAssignment = counts.GetValueOrDefault(StudyDashboardStage.AwaitingAssignment),
                Assigned = counts.GetValueOrDefault(StudyDashboardStage.Assigned),
                Responded = counts.GetValueOrDefault(StudyDashboardStage.Responded),
                InDiwan = counts.GetValueOrDefault(StudyDashboardStage.InDiwan),
                StartOrdered = counts.GetValueOrDefault(StudyDashboardStage.StartOrdered),
                Delivered = counts.GetValueOrDefault(StudyDashboardStage.Delivered),
                Cancelled = counts.GetValueOrDefault(StudyDashboardStage.Cancelled)
            };
        }
    }
}
