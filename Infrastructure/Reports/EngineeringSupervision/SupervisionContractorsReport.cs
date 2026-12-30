using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Evaluations;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>
    /// سجل المقاولين المشترك بين الفروع، بلا أرقامهم الوطنية وهواتفهم. وأرقام كل مقاول (عروضه وعقوده وغراماته وإنذاراته) من فرع المستخدم؛
    /// وتقييمه من بطاقات كل الفروع كما في صفحته.
    /// </summary>
    public class SupervisionContractorsReport : SupervisionReport
    {
        private const string Specialty = "specialty", Contracted = "contracted";

        private readonly ISupervisionEvaluationService _evaluations;

        public SupervisionContractorsReport(DataContext db, ISupervisionEvaluationService evaluations) : base(db) => _evaluations = evaluations;

        public override string Key => "supervision-contractors";
        public override string Title => "سجل المقاولين وأداؤهم";
        public override string Description => "المقاولون باختصاصهم وحالتهم وصلاحية وثائقهم، وعدد عروضهم وعقودهم وقيمتها، وتقييمهم";
        public override string Permission => "ExportSupervisionContractorsReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            // الفرع لأرقامه، ولا مشروع لسجل مشترك
            var filters = (await ScopeFiltersAsync(viewer, ct)).Where(f => f.Key == Branch).ToList();
            filters.Add(EnumFilter<SupervisionContractorKind>(Kind, "النوع", SupervisionRules.Name));
            filters.Add(EnumFilter<SupervisionContractorStatus>(Status, "الحالة", SupervisionRules.Name));
            filters.Add(Text(Specialty, "الاختصاص", "جزء منه"));
            filters.Add(Select(Contracted, "المتعاقد معهم فقط", YesOnly("وُقّع معهم عقد")));
            return filters;
        }

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch, today) = (run.Filters, BranchOf(run), DateTime.Today);
            var signed = Db.SupervisionContracts.AsNoTracking()
                .Where(c => c.ContractDate != null && c.Status != SupervisionContractStatus.Cancelled && (branch == null || c.Project.BranchId == branch));
            var query = Db.SupervisionContractors.AsNoTracking();
            if (f.Int(Kind) is int kind) query = query.Where(c => (int)c.Kind == kind);
            if (f.Int(Status) is int status) query = query.Where(c => (int)c.Status == status);
            if (Blank(f.Text(Specialty)) is string specialty) query = query.Where(c => c.Specialty != null && c.Specialty.Contains(specialty));
            if (f.Int(Contracted) == 1) query = query.Where(c => signed.Any(s => s.ContractorId == c.Id));

            var (rows, total) = await RowsAsync(query.OrderBy(c => c.Name).ThenBy(c => c.Id).Select(c => c.Id), run,
                ids => Db.SupervisionContractors.AsNoTracking().Where(c => ids.Contains(c.Id)).Select(c => new
                {
                    c.Id, c.Name, c.CompanyName, c.Kind, c.Specialty, c.Status, c.StatusUntil, c.StatusReason, c.CommercialRegister, c.CommercialRegisterExpiry, c.UnionMembership,
                    c.UnionMembershipExpiry
                }), c => c.Id, ct);

            var contractors = rows.Select(c => c.Id).ToList();
            var bids = (await ForAsync(contractors, ids => Db.SupervisionBids.AsNoTracking()
                    .Where(b => ids.Contains(b.ContractorId) && (branch == null || b.Tender.Project.BranchId == branch)).GroupBy(b => b.ContractorId)
                    .Select(g => new { g.Key, Count = g.Count(), Won = g.Count(b => b.Status == SupervisionBidStatus.Awarded) }), ct)).ToDictionary(b => b.Key);
            var contracts = (await ForAsync(contractors, ids => signed.Where(c => ids.Contains(c.ContractorId)).GroupBy(c => new { c.ContractorId, c.Currency })
                    .Select(g => new
                    {
                        g.Key.ContractorId, g.Key.Currency, Count = g.Count(), Value = g.Sum(c => c.Value),
                        Closed = g.Count(c => c.Status == SupervisionContractStatus.FinallyAccepted || c.Status == SupervisionContractStatus.Terminated)
                    }), ct)).ToLookup(c => c.ContractorId);
            var seesPenalties = run.Viewer.Has(SupervisionPermissions.ViewPenalties);
            var penalties = (!seesPenalties ? [] : await ForAsync(contractors, ids => Db.SupervisionPenalties.AsNoTracking()
                    .Where(p => p.Document.Status == SupervisionDocumentStatus.Archived && ids.Contains(p.Document.Contract!.ContractorId) && (branch == null || p.Document.BranchId == branch))
                    .GroupBy(p => new { p.Document.Contract!.ContractorId, p.Document.Contract.Currency })
                    .Select(g => new { g.Key.ContractorId, g.Key.Currency, Amount = g.Sum(p => p.Amount) }), ct)).ToLookup(p => p.ContractorId);
            var seesWarnings = run.Viewer.Has(SupervisionPermissions.ViewWarnings);
            var warnings = (!seesWarnings ? [] : await ForAsync(contractors, ids => Db.SupervisionWarnings.AsNoTracking()
                    .Where(w => w.Document.Status == SupervisionDocumentStatus.Archived && ids.Contains(w.Document.Contract!.ContractorId) && (branch == null || w.Document.BranchId == branch))
                    .GroupBy(w => w.Document.Contract!.ContractorId).Select(g => new { g.Key, Count = g.Count() }), ct)).ToDictionary(w => w.Key, w => w.Count);
            var seesRating = run.Viewer.Has(SupervisionPermissions.ViewEvaluations);
            var ratings = (seesRating ? await ForAsync(contractors, _evaluations.GetRatingsAsync) : []).ToLookup(r => r.ContractorId);

            return Build(run, rows.Select(c => new
            {
                C = c, Bids = bids.GetValueOrDefault(c.Id), Contracts = contracts[c.Id].ToList(), Penalties = penalties[c.Id].ToList(),
                Rating = SupervisionEvaluationRules.Rating([.. ratings[c.Id]])
            }).ToList(), total,
            [
                new(Col("الاسم"), r => r.C.Name),
                new(Col("الشركة", print: false), r => r.C.CompanyName),
                new(Col("النوع"), r => SupervisionRules.Name(r.C.Kind)),
                new(Col("الاختصاص"), r => r.C.Specialty),
                new(Col("الحالة"), r => SupervisionRules.Name(r.C.Status)
                    + (r.C.Status != SupervisionContractorStatus.Active && SupervisionRules.IsEligible(r.C.Status, r.C.StatusUntil, today) ? " (انتهت المدة)" : string.Empty)),
                new(Col("حتى تاريخ", Ct.Date, print: false), r => r.C.StatusUntil),
                new(Col("سبب الحالة", print: false), r => r.C.StatusReason),
                new(Col("السجل التجاري", print: false), r => r.C.CommercialRegister),
                new(Col("انتهاء السجل", Ct.Date), r => r.C.CommercialRegisterExpiry),
                new(Col("عضوية النقابة", print: false), r => r.C.UnionMembership),
                new(Col("انتهاء العضوية", Ct.Date), r => r.C.UnionMembershipExpiry),
                new(Col("العروض", Ct.Number, sum: true), r => r.Bids?.Count ?? 0),
                new(Col("العروض الفائزة", Ct.Number, sum: true), r => r.Bids?.Won ?? 0),
                new(Col("العقود الموقّعة", Ct.Number, sum: true), r => r.Contracts.Sum(c => c.Count)),
                new(Col("القائمة منها", Ct.Number, sum: true), r => r.Contracts.Sum(c => c.Count - c.Closed)),
                new(Col("قيمة العقود (ل.س)", Ct.Money, sum: true), r => r.Contracts.FirstOrDefault(c => c.Currency == SupervisionCurrency.Syp)?.Value),
                new(Col("قيمة العقود (دولار)", Ct.Money, sum: true), r => r.Contracts.FirstOrDefault(c => c.Currency == SupervisionCurrency.Usd)?.Value),
                new(Col("الغرامات (ل.س)", Ct.Money, print: false, sum: true), r => r.Penalties.FirstOrDefault(p => p.Currency == SupervisionCurrency.Syp)?.Amount, seesPenalties),
                new(Col("الغرامات (دولار)", Ct.Money, print: false, sum: true), r => r.Penalties.FirstOrDefault(p => p.Currency == SupervisionCurrency.Usd)?.Amount, seesPenalties),
                new(Col("الإنذارات", Ct.Number, sum: true), r => warnings.GetValueOrDefault(r.C.Id), seesWarnings),
                new(Col("متوسط التقييم %", Ct.Decimal), r => r.Rating?.AveragePercent, seesRating),
                new(Col("التصنيف"), r => r.Rating?.AverageGradeName, seesRating),
                new(Col("آخر توصية", print: false), r => r.Rating?.LastRecommendationName, seesRating)
            ]);
        }
    }
}
