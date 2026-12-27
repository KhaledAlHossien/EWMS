using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts.Queries.GetAll;
using Application.Features.EngineeringSupervision.FollowUp;
using Application.Features.EngineeringSupervision.Projects.Queries.GetAll;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>متابعة التنفيذ على العقد والمشروع: المدة والتأخير والإنجاز والزيارات والملاحظات، ولكلٍّ ما يملك عرض مصدره</summary>
public sealed class SupervisionFollowUpTests : IDisposable
{
    private static readonly DateTime Today = new(2026, 12, 26);
    private static readonly Viewer Sees = ViewerWith(SupervisionPermissions.ViewQuantities, SupervisionPermissions.ViewVisits);
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static Viewer ViewerWith(params string[] permissions) => new(new User { Id = 1, FullName = "مهندس", Email = "e@x", PasswordHash = "x", RoleId = 1, Role = new Role { Name = "مهندس" } }, permissions.ToHashSet());

    private static SupervisionProgressPoint At(decimal percent, int day, decimal? value = null) => new(percent, Today.AddDays(day), value);

    private static SupervisionContractFollowUpRow Row(SupervisionContractStatus status = SupervisionContractStatus.Running, decimal value = 1000, int startedDaysAgo = 50, int duration = 100,
        SupervisionProgressPoint? measured = null, SupervisionProgressPoint? written = null, SupervisionProgressPoint? visited = null, DateTime? ended = null,
        SupervisionCurrency currency = SupervisionCurrency.Syp, decimal? rate = null) => new()
    {
        ContractId = 1,
        ProjectId = 1,
        Status = status,
        Value = value,
        Currency = currency,
        UsdToSypRate = rate,
        CommencementDate = status >= SupervisionContractStatus.Running ? Today.AddDays(-startedDaysAgo) : null,
        DurationDays = duration,
        ActualEndDate = ended,
        Measured = measured,
        Written = written,
        Visited = visited,
        LastVisitAt = Today.AddDays(-4),
        NextVisitDate = Today.AddDays(3),
        VisitsAwaitingResults = 1,
        OpenFindings = 5,
        OverdueFindings = 2,
        UrgentFindings = 1
    };

    [Fact]
    public void Time_runs_from_commencement_until_the_actual_end()
    {
        SupervisionContractFollowUpDto Of(SupervisionContractFollowUpRow row) => SupervisionFollowUpRules.Contract(row, Sees, Today);
        (int?, int?, int) Time(SupervisionContractFollowUpDto dto) => (dto.ElapsedPercent, dto.DaysLeft, dto.DelayDays);
        Assert.Equal((50, 50, 0), Time(Of(Row())));
        Assert.Equal((100, 0, 0), Time(Of(Row(startedDaysAgo: 100))));      // يوم الإنجاز التعاقدي نفسه
        Assert.Equal((130, null, 30), Time(Of(Row(startedDaysAgo: 130))));
        Assert.Equal((null, null, 0), Time(Of(Row(SupervisionContractStatus.AwaitingCommencement))));
        // انتهى متأخراً عشرة أيام ثم مضى عليه زمن: التأخير ثابت
        Assert.Equal((110, null, 10), Time(Of(Row(SupervisionContractStatus.WorksEnded, startedDaysAgo: 300, ended: Today.AddDays(-190)))));
        Assert.Equal((null, null, 0), Time(Of(Row(SupervisionContractStatus.Terminated, startedDaysAgo: 300))));
        Assert.Null(Of(Row(SupervisionContractStatus.Terminated)).NextVisitAt);
        Assert.Equal(Today.AddDays(3), Of(Row()).NextVisitAt);
    }

    [Fact]
    public void Measured_progress_wins_and_the_latest_estimate_is_beside_it()
    {
        (decimal?, bool, decimal?, decimal?) Of(SupervisionContractFollowUpRow row, Viewer? viewer = null)
        {
            var dto = SupervisionFollowUpRules.Contract(row, viewer ?? Sees, Today);
            return (dto.ProgressPercent, dto.ProgressIsMeasured, dto.MeasuredPercent, dto.EstimatedPercent);
        }
        Assert.Equal((null, false, null, null), Of(Row()));
        Assert.Equal((40m, true, 40m, 55m), Of(Row(measured: At(40, -20, 400), written: At(45, -20), visited: At(55, -2))));
        Assert.Equal((55m, false, null, 55m), Of(Row(written: At(45, -20), visited: At(55, -2))));
        Assert.Equal((45m, false, null, 45m), Of(Row(written: At(45, -1), visited: At(55, -2))));
        Assert.Equal((45m, false, null, 45m), Of(Row(written: At(45, -2), visited: new(55, Today.AddDays(-2).AddHours(9)))));   // في اليوم نفسه يُقدَّم المحضر
        Assert.Equal((100m, false, null, 100m), Of(Row(SupervisionContractStatus.WorksEnded, written: At(90, -9), visited: At(95, -5), ended: Today.AddDays(-5))));

        // لا يُعرض رقم من مصدر لا يملك عرضه
        var row = Row(measured: At(40, -20, 400), written: At(45, -20), visited: At(55, -2));
        Assert.Equal((55m, false, null, 55m), Of(row, ViewerWith(SupervisionPermissions.ViewVisits)));
        Assert.Equal((40m, true, 40m, 45m), Of(row, ViewerWith(SupervisionPermissions.ViewQuantities)));
        var none = SupervisionFollowUpRules.Contract(row, ViewerWith(SupervisionPermissions.ViewContracts), Today);
        Assert.Equal((null, null, null, null, null, 50), (none.ProgressPercent, none.ExecutedValue, none.OpenFindings, none.VisitsAwaitingResults, none.LastVisitAt, none.ElapsedPercent));
    }

    [Fact]
    public void The_project_averages_its_signed_contracts_by_value()
    {
        SupervisionProjectFollowUpDto Of(params SupervisionContractFollowUpRow[] rows) => SupervisionFollowUpRules.Project(rows, Sees, Today);
        Assert.Equal((null, false), (Of().ProgressPercent, Of().ProgressIsMeasured));
        Assert.Null(Of(Row(), Row()).ProgressPercent);

        var project = Of(Row(value: 3000, measured: At(60, -1)), Row(value: 1000, startedDaysAgo: 130), Row(value: 1000, startedDaysAgo: 112, measured: At(80, -1)),
            Row(SupervisionContractStatus.Preparing, 9000), Row(SupervisionContractStatus.Cancelled, 9000), Row(SupervisionContractStatus.Terminated, 9000, measured: At(10, -1)));
        Assert.Equal((52m, false), (project.ProgressPercent, project.ProgressIsMeasured));   // (180000 + 0 + 80000) / 5000
        Assert.Equal((2, 30), (project.DelayedContracts, project.DelayDays));
        Assert.Equal((15, 6, 3, 3), (project.OpenFindings, project.OverdueFindings, project.UrgentFindings, project.VisitsAwaitingResults));
        Assert.True(Of(Row(measured: At(60, -1)), Row(measured: At(20, -1))).ProgressIsMeasured);

        // عملتان: بسعر الصرف المكتوب، ومن دونه لا متوسط
        var syp = Row(value: 10_000, measured: At(20, -1));
        Assert.Equal(60m, Of(syp, Row(value: 1, currency: SupervisionCurrency.Usd, rate: 10_000, measured: At(100, -1))).ProgressPercent);
        Assert.Null(Of(syp, Row(value: 1, currency: SupervisionCurrency.Usd, measured: At(100, -1))).ProgressPercent);
        Assert.Equal(100m, Of(Row(value: 5, currency: SupervisionCurrency.Usd, measured: At(100, -1))).ProgressPercent);   // عملة واحدة لا تحتاج سعراً

        var limited = SupervisionFollowUpRules.Project([Row(startedDaysAgo: 130)], ViewerWith(SupervisionPermissions.ViewContracts), Today);
        Assert.Equal((null, null, 30), (limited.OpenFindings, limited.LastVisitAt, limited.DelayDays));
    }

    [Fact]
    public async Task Pages_carry_the_follow_up_of_what_was_recorded()
    {
        _w.AddUser(20, Branch, "عقود فقط", SupervisionPermissions.ViewContracts, SupervisionPermissions.ViewProjects);
        var project = await _w.Open();
        var late = await _w.AddRunning(project.Id, 100, Item("1.1", 100, 40));
        var onTime = await _w.AddRunning(project.Id, 20);
        await _w.Measured(late.Id, Day(-100), Day(-60), (late.Items[0].Id, 25));
        var first = await _w.Visited(late.Id, Day(-30).AddHours(9), [Finding("تشقق", Day(-9), SupervisionFindingPriority.Urgent), Finding("تسرب")], percent: 35, next: Day(-20));
        await _w.AddVisit(late.Id, Day(-3));
        await _w.Visited(onTime.Id, Day(-2), percent: 10, next: Day(6));

        var contract = (await _w.Contract(late.Id)).FollowUp;
        Assert.Equal((111, null, 10), (contract.ElapsedPercent, contract.DaysLeft, contract.DelayDays));   // المدة 90 يوماً
        Assert.Equal((25m, true, 35m, Day(-30).AddHours(9), 1000m), (contract.ProgressPercent, contract.ProgressIsMeasured, contract.EstimatedPercent, contract.EstimatedAt, contract.ExecutedValue));
        Assert.Equal((Day(-30).AddHours(9), Day(-20), 1, 2, 1, 1),
            (contract.LastVisitAt, contract.NextVisitAt, contract.VisitsAwaitingResults, contract.OpenFindings, contract.OverdueFindings, contract.UrgentFindings));
        await _w.AddVisit(late.Id, Day(2).AddHours(8));
        Assert.Equal(Day(2).AddHours(8), (await _w.Contract(late.Id)).FollowUp.NextVisitAt);   // المسجّلة قبل الموعد المقترح

        var whole = (await _w.Project(project.Id)).FollowUp;
        // العقد الأول قيمته 4,000 ونسبته 25، والثاني 10,000 ونسبته 10
        Assert.Equal((14.29m, false, 1, 10, 2, Day(-2), Day(2).AddHours(8)), (whole.ProgressPercent, whole.ProgressIsMeasured, whole.DelayedContracts, whole.DelayDays, whole.OpenFindings,
            whole.LastVisitAt, whole.NextVisitAt));
        var listed = (await _w.As(Head, new GetSupervisionProjectsQuery(new SupervisionProjectFilterDto()))).Items.Single().FollowUp;
        Assert.Equal((whole.ProgressPercent, whole.OverdueFindings), (listed.ProgressPercent, listed.OverdueFindings));

        // المتأخرة وحدها
        var delayed = await _w.As(Head, new GetSupervisionContractsQuery(new SupervisionContractFilterDto { Delayed = true }));
        Assert.Equal([late.Id], delayed.Items.Select(c => c.Id));
        Assert.Equal(10, delayed.Items[0].FollowUp.DelayDays);
        Assert.Equal(2, (await _w.As(Head, new GetSupervisionContractsQuery(new SupervisionContractFilterDto()))).TotalCount);

        var bare = await _w.Contract(late.Id, 20);
        Assert.Equal((null, null, null, 10), (bare.FollowUp.ProgressPercent, bare.FollowUp.OpenFindings, bare.FollowUp.LastVisitAt, bare.FollowUp.DelayDays));
        Assert.Equal((null, 10), ((await _w.Project(project.Id, 20)).FollowUp.ProgressPercent, (await _w.Project(project.Id, 20)).FollowUp.DelayDays));

        // وما أُلغي أو أُعيد إلى مسودة لا يُحسب
        Assert.NotNull(first.Document.Number);
        await _w.ToDraft(_w.Read(db => db.SupervisionQuantityReports.Single().DocumentId));
        Assert.Equal((35m, false, null), ((await _w.Contract(late.Id)).FollowUp.ProgressPercent, (await _w.Contract(late.Id)).FollowUp.ProgressIsMeasured, (await _w.Contract(late.Id)).FollowUp.ExecutedValue));
    }

    [Fact]
    public async Task Documents_are_counted_on_the_contract_and_the_project()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes));
        await _w.AddVisit(contract.Id, Day(1));
        Assert.Equal((2, 1), ((await _w.Contract(contract.Id)).DocumentsCount, (await _w.Contract(contract.Id)).DraftDocumentsCount));   // المباشرة مؤرشفة والزيارة مسودة
        Assert.Equal((3, 2), ((await _w.Project(project.Id)).DocumentsCount, (await _w.Project(project.Id)).DraftDocumentsCount));
        Assert.False((await _w.Project(project.Id)).CanDelete);
    }
}
