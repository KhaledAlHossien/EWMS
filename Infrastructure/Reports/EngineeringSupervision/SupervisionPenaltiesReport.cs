using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Penalties;
using Application.Interfaces.Reports;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;

namespace Infrastructure.Reports.EngineeringSupervision
{
    /// <summary>كتب غرامات التأخير، والعقود المتأخرة التي لم يُكتب لها كتاب بعد وغرامتها المقدّرة حتى اليوم</summary>
    public class SupervisionPenaltiesReport : SupervisionReport
    {
        private const string Letters = "1", Unwritten = "2";

        public SupervisionPenaltiesReport(DataContext db) : base(db) { }

        public override string Key => "supervision-penalties";
        public override string Title => "التأخير وغراماته";
        public override string Description => "كتب الغرامة بأيامها ونسبتها ومبلغها، والعقود المتأخرة بلا كتاب بغرامة مقدّرة حتى اليوم";
        public override string Permission => "ExportSupervisionPenaltiesReport";

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            var filters = await ScopeFiltersAsync(viewer, ct);
            filters.Add(await ContractorFilterAsync(viewer, ct));
            filters.Add(Select(Kind, "المعروض", [new(Letters, "كتب الغرامة"), new(Unwritten, "تأخير بلا كتاب")], hint: "الاثنان إن تُرك فارغاً، والكتب وحدها مع تاريخ الكتاب"));
            filters.AddRange(Between("تاريخ الكتاب"));
            return filters;
        }

        private sealed record Row(int ContractId, SupervisionCurrency Currency, decimal ContractValue,
            SupervisionDocumentStatus? Letter, string? LetterNumber, DateTime? LetterDate, DateTime DelayFrom, DateTime DelayTo, int CalendarDays, int FridayDays, int JustifiedDays,
            decimal AppliedPercent, decimal CapPercent, decimal Amount);

        public override async Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var (f, branch) = (run.Filters, BranchOf(run));
            // تأخير بلا كتاب لا تاريخ كتاب له: لا يظهر مع فترته إلا حين يُطلب وحده
            var kind = f.Text(Kind) ?? (f.Date(From) != null || f.Date(To) != null ? Letters : null);
            List<Row> rows = [];
            if (kind != Letters) rows.AddRange((await UnwrittenAsync(run, branch, DateTime.Today, ct)).OrderByDescending(r => r.CalendarDays).ThenBy(r => r.ContractId));
            if (kind != Unwritten) rows.AddRange((await LettersAsync(run, branch, ct)).OrderByDescending(r => r.LetterDate).ThenByDescending(r => r.LetterNumber));

            // نصوص العقود للصفوف المعروضة وحدها
            var shown = Shown(run, rows);
            var contracts = (await ForAsync(shown.Select(r => r.ContractId), ids => Db.SupervisionContracts.AsNoTracking().Where(c => ids.Contains(c.Id)).Select(c => new
            {
                c.Id, c.Number, c.Title, BranchName = c.Project.Branch.Name, ProjectCode = c.Project.Code, ContractorName = c.Contractor.Name
            }), ct)).ToDictionary(c => c.Id);

            return Build(run, shown, rows.Count,
            [
                new(Col("الفرع"), r => contracts[r.ContractId].BranchName, branch == null),
                new(Col("كود المشروع"), r => contracts[r.ContractId].ProjectCode),
                new(Col("رقم العقد"), r => contracts[r.ContractId].Number),
                new(Col("موضوع العقد", print: false), r => contracts[r.ContractId].Title),
                new(Col("المقاول"), r => contracts[r.ContractId].ContractorName),
                new(Col("الكتاب"), r => r.Letter is { } letter ? SupervisionRules.Name(letter) : "لم يُكتب"),
                new(Col("رقم الكتاب"), r => r.LetterNumber),
                new(Col("تاريخ الكتاب", Ct.Date), r => r.LetterDate),
                new(Col("الإنجاز التعاقدي", Ct.Date), r => r.DelayFrom),
                new(Col("التأخير حتى", Ct.Date), r => r.DelayTo),
                new(Col("أيام التأخير", Ct.Number), r => r.CalendarDays),
                new(Col("منها أيام الجمعة", Ct.Number, print: false), r => r.FridayDays),
                new(Col("منها أيام مبررة", Ct.Number, print: false), r => r.JustifiedDays),
                new(Col("النسبة المطبقة %", Ct.Decimal), r => r.AppliedPercent),
                new(Col("بلغت السقف"), r => Yes(r.AppliedPercent > 0 && r.AppliedPercent >= r.CapPercent)),
                new(Col("عملة العقد"), r => SupervisionRules.Name(r.Currency)),
                new(Col("قيمة العقد", Ct.Money, print: false), r => r.ContractValue),
                new(Col("الغرامة (ل.س)", Ct.Money, sum: true), r => r.Letter == SupervisionDocumentStatus.Archived ? In(SupervisionCurrency.Syp, r.Currency, r.Amount) : null),
                new(Col("الغرامة (دولار)", Ct.Money, sum: true), r => r.Letter == SupervisionDocumentStatus.Archived ? In(SupervisionCurrency.Usd, r.Currency, r.Amount) : null),
                new(Col("غير نهائية: مقدّرة أو بكتاب لم يُؤرشف", Ct.Money), r => r.Letter == SupervisionDocumentStatus.Archived ? null : r.Amount)
            ]);
        }

        private async Task<IEnumerable<Row>> LettersAsync(ReportRun run, int? branch, CancellationToken ct)
        {
            var f = run.Filters;
            var query = Db.SupervisionPenalties.AsNoTracking().Where(p => p.Document.Status != SupervisionDocumentStatus.Cancelled && (branch == null || p.Document.BranchId == branch));
            if (f.Int(Project) is int project) query = query.Where(p => p.Document.ProjectId == project);
            if (f.Int(Contractor) is int contractor) query = query.Where(p => p.Document.Contract!.ContractorId == contractor);
            if (f.Date(From) is DateTime from) query = query.Where(p => p.Document.DocumentDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(p => p.Document.DocumentDate <= to);
            return (await query.Select(p => new
            {
                p.Document.ContractId, p.Document.Contract!.Currency, p.ContractValue, p.Document.Status, p.Document.Number, p.Document.DocumentDate,
                p.DelayFrom, p.DelayTo, p.CalendarDays, p.FridayDays, p.JustifiedDays, p.AppliedPercent, p.CapPercent, p.Amount
            }).ToListAsync(ct))
            .Select(p => new Row(p.ContractId!.Value, p.Currency, p.ContractValue, p.Status, p.Number, p.DocumentDate,
                p.DelayFrom, p.DelayTo, p.CalendarDays, p.FridayDays, p.JustifiedDays, p.AppliedPercent, p.CapPercent, p.Amount));
        }

        /// <summary>من المباشرة حتى الاستلام المؤقت: بعد الاستلام النهائي لا يُكتب كتاب غرامة</summary>
        private async Task<IEnumerable<Row>> UnwrittenAsync(ReportRun run, int? branch, DateTime today, CancellationToken ct)
        {
            var f = run.Filters;
            var query = Db.SupervisionContracts.AsNoTracking().Where(c => (branch == null || c.Project.BranchId == branch)
                && c.Status >= SupervisionContractStatus.Running && c.Status <= SupervisionContractStatus.ProvisionallyAccepted
                && c.CommencementDate != null && c.CommencementDate.Value.AddDays(c.DurationDays + c.ExtensionDays) < (c.ActualEndDate ?? today)
                && !Db.SupervisionPenalties.Any(p => p.Document.ContractId == c.Id && p.Document.Status != SupervisionDocumentStatus.Cancelled));
            if (f.Int(Project) is int project) query = query.Where(c => c.ProjectId == project);
            if (f.Int(Contractor) is int contractor) query = query.Where(c => c.ContractorId == contractor);
            return (await query.Select(c => new
            {
                c.Id, c.Currency, Value = c.Value + c.ChangesValue, c.CommencementDate, DurationDays = c.DurationDays + c.ExtensionDays, c.JustifiedDays, c.ActualEndDate, c.DailyPenaltyPercent, c.PenaltyDoublesEveryDays, c.PenaltyCapPercent
            }).ToListAsync(ct))
            .Select(c =>
            {
                var (from, to) = (SupervisionRules.PlannedEnd(c.CommencementDate, c.DurationDays)!.Value, (c.ActualEndDate ?? today).Date);
                var (calendar, fridays, percent, amount) = SupervisionPenaltyRules.Estimate(from, to, c.JustifiedDays, c.DailyPenaltyPercent, c.PenaltyDoublesEveryDays, c.PenaltyCapPercent, c.Value);
                return new Row(c.Id, c.Currency, c.Value, null, null, null, from, to, calendar, fridays, c.JustifiedDays,
                    percent, c.PenaltyCapPercent, amount);
            });
        }
    }
}
