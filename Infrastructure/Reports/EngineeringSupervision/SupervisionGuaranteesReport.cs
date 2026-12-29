using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Dashboards;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>التأمينات والكفالات: تأمينات العقود وتأمينات العروض معاً، ومواعيد انتهائها وما يمكن الإفراج عنه</summary>
    public class SupervisionGuaranteesReport : SupervisionReport
    {
        private const string Days = "days", Releasable = "releasable";

        public SupervisionGuaranteesReport(DataContext db) : base(db) { }

        public override string Key => "supervision-guarantees";
        public override string Title => "التأمينات والكفالات";
        public override string Description => "التأمينات المحجوزة والمفرج عنها والمصادرة بمصارفها ومبالغها، وما انتهت مدته أو قاربت، وما انتهت الحاجة إليه";
        public override string Permission => "ExportSupervisionGuaranteesReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var filters = await ScopeFiltersAsync(viewer, ct);
            filters.Add(await ContractorFilterAsync(viewer, ct, bids: true));
            filters.Add(EnumFilter<SupervisionGuaranteeKind>(Kind, "نوع التأمين", SupervisionRules.Name));
            filters.Add(EnumFilter<SupervisionGuaranteeStatus>(Status, "الحالة", SupervisionRules.Name));
            filters.Add(Number(Days, "المحجوزة التي تنتهي خلال (يوم)", "وما انتهت مدته منها"));
            filters.Add(Select(Releasable, "انتهت الحاجة إليها", YesOnly("المحجوزة التي يمكن الإفراج عنها")));
            return filters;
        }

        /// <summary>كفالات العقود ثم تأمينات العروض، كلٌّ من طريقه إلى المشروع: استعلامان أخف من واحد يجمعهما</summary>
        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch, today) = (run.Filters, BranchOf(run), DateTime.Today);
            var all = Db.SupervisionGuarantees.AsNoTracking();
            if (f.Int(Kind) is int kind) all = all.Where(g => (int)g.Kind == kind);
            if (f.Int(Status) is int status) all = all.Where(g => (int)g.Status == status);
            if (f.Int(Days) is int days)
            {
                var until = today.AddDays(days);
                all = all.Where(g => g.Status == SupervisionGuaranteeStatus.Held && g.ExpiryDate <= until);
            }
            if (f.Int(Releasable) == 1) all = all.Where(g => g.Status == SupervisionGuaranteeStatus.Held);
            var ofContracts = all.Where(g => g.ContractId != null && (branch == null || g.Contract!.Project.BranchId == branch));
            var ofBids = all.Where(g => g.BidId != null && (branch == null || g.Bid!.Tender.Project.BranchId == branch));
            if (f.Int(Project) is int project)
                (ofContracts, ofBids) = (ofContracts.Where(g => g.Contract!.ProjectId == project), ofBids.Where(g => g.Bid!.Tender.ProjectId == project));
            if (f.Int(Contractor) is int contractor)
                (ofContracts, ofBids) = (ofContracts.Where(g => g.Contract!.ContractorId == contractor), ofBids.Where(g => g.Bid!.ContractorId == contractor));

            // الأرقام والحالات أولاً: قراءة نصوص الكفالات كلها تطلب من الذاكرة بقدرها، والمعروض منها قد يكون خمسين
            var found = await ofContracts.Select(g => new
            {
                g.Id, g.Status, g.ExpiryDate, Contract = (SupervisionContractStatus?)g.Contract!.Status, Tender = (SupervisionTenderStatus?)null, Bid = (SupervisionBidStatus?)null
            }).ToListAsync(ct);
            found.AddRange(await ofBids.Select(g => new
            {
                g.Id, g.Status, g.ExpiryDate, Contract = (SupervisionContractStatus?)null, Tender = (SupervisionTenderStatus?)g.Bid!.Tender.Status, Bid = (SupervisionBidStatus?)g.Bid.Status
            }).ToListAsync(ct));
            if (f.Int(Releasable) == 1) found = found.Where(g => SupervisionDeadlineRules.IsReleasable(g.Contract, g.Tender, g.Bid)).ToList();
            var shown = Shown(run, found.OrderBy(g => g.Status).ThenBy(g => g.ExpiryDate ?? DateTime.MaxValue).ThenBy(g => g.Id).ToList());

            var texts = (await ForAsync(shown.Where(g => g.Contract != null).Select(g => g.Id), ids => Db.SupervisionGuarantees.AsNoTracking().Where(g => ids.Contains(g.Id)).Select(g => new
            {
                Guarantee = g, BranchName = g.Contract!.Project.Branch.Name, ProjectCode = g.Contract.Project.Code, ProjectName = g.Contract.Project.Name,
                ContractorName = g.Contract.Contractor.Name, Owner = g.Contract.Number ?? g.Contract.Title
            }), ct)).ToDictionary(g => g.Guarantee.Id);
            foreach (var bid in await ForAsync(shown.Where(g => g.Contract == null).Select(g => g.Id), ids => Db.SupervisionGuarantees.AsNoTracking().Where(g => ids.Contains(g.Id)).Select(g => new
                     {
                         Guarantee = g, BranchName = g.Bid!.Tender.Project.Branch.Name, ProjectCode = g.Bid.Tender.Project.Code, ProjectName = g.Bid.Tender.Project.Name,
                         ContractorName = g.Bid.Contractor.Name, Owner = g.Bid.Tender.Number
                     }), ct)) texts[bid.Guarantee.Id] = bid;
            var rows = shown.Where(g => texts.ContainsKey(g.Id)).Select(g => new
            {
                g.Status, Text = texts[g.Id], Row = texts[g.Id].Guarantee, IsReleasable = SupervisionDeadlineRules.IsReleasable(g.Contract, g.Tender, g.Bid)
            }).ToList();

            return Build(run, rows, found.Count,
            [
                new(Col("الفرع"), r => r.Text.BranchName, branch == null),
                new(Col("النوع"), r => SupervisionRules.Name(r.Row.Kind)),
                new(Col("الشكل"), r => SupervisionRules.Name(r.Row.Form)),
                new(Col("رقم الكفالة"), r => r.Row.Number),
                new(Col("المصرف"), r => r.Row.BankName),
                new(Col("المقاول"), r => r.Text.ContractorName),
                new(Col("كود المشروع"), r => r.Text.ProjectCode),
                new(Col("المشروع", print: false), r => r.Text.ProjectName),
                new(Col("العقد أو العملية"), r => r.Text.Owner),
                new(Col("المبلغ (ل.س)", Ct.Money, sum: true), r => In(SupervisionCurrency.Syp, r.Row.Currency, r.Row.Amount)),
                new(Col("المبلغ (دولار)", Ct.Money, sum: true), r => In(SupervisionCurrency.Usd, r.Row.Currency, r.Row.Amount)),
                new(Col("تاريخ الإصدار", Ct.Date, print: false), r => r.Row.IssueDate),
                new(Col("تاريخ الانتهاء", Ct.Date), r => r.Row.ExpiryDate),
                new(Col("الأيام الباقية", Ct.Number), r => r.Status == SupervisionGuaranteeStatus.Held && r.Row.ExpiryDate is DateTime expiry ? (expiry.Date - today).Days : null),
                new(Col("الحالة"), r => SupervisionRules.Name(r.Status)),
                new(Col("الموقف"), r => r.Status != SupervisionGuaranteeStatus.Held ? null
                    : r.IsReleasable ? "انتهت الحاجة إليه" : r.Row.ExpiryDate?.Date < today ? "انتهت مدته" : null),
                new(Col("تاريخ القرار", Ct.Date, print: false), r => r.Row.DecisionDate),
                new(Col("سبب القرار", print: false), r => r.Row.DecisionReason)
            ]);
        }
    }
}
