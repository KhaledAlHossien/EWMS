using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.CentralStudies;
using Application.Interfaces.Reports;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Ct = Application.DTOs.Response.Reports.ReportColumnType;
using static Application.Features.Reports.ReportFilters;
using static Infrastructure.Reports.CentralStudies.StudyReportData;

namespace Infrastructure.Reports.CentralStudies
{
    /// <summary>
    /// التكلفة التقديرية من إشعارات الرد: المساحات حسب نوع البناء، والتكلفة المبدئية ومجموع جدول التكلفة بعملة الرد،
    /// ومعادلها بالليرة (الرد بالدولار × سعر الصرف المدخل فيه؛ بلا سعر يبقى فارغاً) — حدّ صفحات الدراسات. المجموع على عمود الليرة فقط.
    /// </summary>
    public class StudyCostsReport : ReportBase
    {
        private const string Status = "status", Recommendation = "recommendation";

        public StudyCostsReport(DataContext db) : base(db) { }

        public override string Key => "study-costs";
        public override string Title => "التكلفة التقديرية للدراسات";
        public override string Group => "فرع الدراسات";
        public override string Description => "إشعارات الرد في فترة: المساحات حسب نوع البناء والتكلفة المبدئية ومجموع جدول التكلفة ومعادله بالليرة والمدة المطلوبة";
        public override string Permission => "ExportStudyCostsReport";
        public override bool Landscape => true;

        public override async Task<List<ReportFilterDto>> GetFiltersAsync(Viewer viewer, CancellationToken ct)
        {
            if (Limit(viewer) == 0) return [];
            var filters = Period(YearStart, YearEnd).ToList();
            filters.AddRange(await BranchFiltersAsync(Db, viewer, ct));
            filters.Add(GovernorateFilter());
            filters.Add(WorkTypeFilter());
            filters.Add(Select(Recommendation, "التوصية", Enum.GetValues<StudyRecommendation>().Select(r => new ReportOptionDto(((int)r).ToString(), StudyRules.Name(r)))));
            filters.Add(Select(Status, "حالة الرد", Enum.GetValues<StudyDocumentStatus>().Select(s => new ReportOptionDto(((int)s).ToString(), StudyRules.Name(s))),
                hint: "كل الحالات عدا الملغاة إن تُرك فارغاً"));
            return filters;
        }

        public override Task<ReportTableDto> RunAsync(ReportRun run, CancellationToken ct)
        {
            var f = run.Filters;
            var requestIds = Apply(Requests(Db, run.Viewer), f).Select(r => r.Id);
            var query = Db.StudyAssignmentResponses.AsNoTracking().Where(r => requestIds.Contains(r.Assignment.RequestId));
            if (f.Date(From) is DateTime from) query = query.Where(r => r.ResponseDate >= from);
            if (f.EndOfDay(To) is DateTime to) query = query.Where(r => r.ResponseDate <= to);
            if (f.Int(Recommendation) is int recommendation) query = query.Where(r => (int)r.Recommendation == recommendation);
            query = f.Int(Status) is int status
                ? query.Where(r => (int)r.Status == status)
                : query.Where(r => r.Status != StudyDocumentStatus.Cancelled);

            var rows = query
                .OrderBy(r => r.ResponseDate).ThenBy(r => r.Id)
                .Select(r => new
                {
                    r.ResponseNumber,
                    r.ResponseDate,
                    ProjectCode = r.Assignment.ProjectCode,
                    r.Assignment.Request.MainBeneficiary,
                    r.Assignment.Request.GovernorateCode,
                    r.Assignment.Request.WorkType,
                    Following = r.Assignment.FollowingDepartment.Name,
                    r.Recommendation,
                    r.Status,
                    r.SiteArea,
                    Rehabilitation = r.Buildings.Where(b => b.BuildingType == StudyBuildingType.Rehabilitation).Sum(b => (decimal?)b.BuildingsArea),
                    NewConstruction = r.Buildings.Where(b => b.BuildingType == StudyBuildingType.NewConstruction).Sum(b => (decimal?)b.BuildingsArea),
                    Partial = r.Buildings.Where(b => b.BuildingType == StudyBuildingType.PartialRehabilitation).Sum(b => (decimal?)b.BuildingsArea),
                    r.CostsInUsd,
                    r.UsdToSypRate,
                    r.InitialCost,
                    TableTotal = r.CostItems.Sum(c => (decimal?)(c.Quantity * c.UnitPrice * c.Repetitions)),
                    r.RequiredDays,
                    r.PlanningOfficeDays
                });

            ReportColumnDto[] columns =
            [
                Col("رقم الرد"), Col("تاريخ الرد", Ct.Date), Col("كود المشروع"), Col("الجهة المستفيدة"), Col("المحافظة", print: false),
                Col("نوع العمل", print: false), Col("القسم المتابع", print: false), Col("التوصية"), Col("الحالة", print: false),
                Col("مساحة الموقع م²", Ct.Decimal, sum: true), Col("إعادة تأهيل م²", Ct.Decimal, sum: true),
                Col("إنشاء جديد م²", Ct.Decimal, sum: true), Col("تأهيل جزئي م²", Ct.Decimal, sum: true),
                Col("العملة"), Col("سعر الصرف", Ct.Decimal, print: false), Col("التكلفة المبدئية (بعملة الرد)", Ct.Decimal),
                Col("مجموع جدول التكلفة (بعملة الرد)", Ct.Decimal), Col("مجموع الجدول بالليرة", Ct.Money, sum: true), Col("المدة (يوم)", Ct.Number),
                Col("مدة مكتب التخطيط (يوم)", Ct.Number, print: false)
            ];
            return QueryAsync(rows, run, columns, x =>
            {
                var total = x.TableTotal ?? 0m;
                decimal? syp = !x.CostsInUsd ? total : x.UsdToSypRate is decimal rate ? total * rate : null;
                return
                [
                    x.ResponseNumber, x.ResponseDate.Date, x.ProjectCode, x.MainBeneficiary, Governorates.NameOf(x.GovernorateCode),
                    StudyRules.Name(x.WorkType), x.Following, StudyRules.Name(x.Recommendation), StudyRules.Name(x.Status),
                    x.SiteArea, x.Rehabilitation, x.NewConstruction, x.Partial,
                    x.CostsInUsd ? "دولار" : "ليرة", x.CostsInUsd ? x.UsdToSypRate : null, x.InitialCost, total, syp, x.RequiredDays, x.PlanningOfficeDays
                ];
            }, ct);
        }
    }
}
