using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetOptions;
using Application.Features.EngineeringSupervision.Dashboards;
using Application.Features.EngineeringSupervision.Dashboards.Queries.GetContracting;
using Application.Features.EngineeringSupervision.Dashboards.Queries.GetWaiting;
using Application.Features.EngineeringSupervision.Guarantees.Queries.GetAll;
using Application.Features.EngineeringSupervision.Projects.Queries.GetOptions;
using Application.Features.EngineeringSupervision.Tenders.Commands.Announce;
using Application.Features.EngineeringSupervision.Tenders.Commands.Approve;
using Application.Features.EngineeringSupervision.Tenders.Commands.Cancel;
using Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract;
using Application.Features.EngineeringSupervision.Tenders.Commands.Retender;
using Application.Features.EngineeringSupervision.Tenders.Commands.ReturnToDraft;
using Application.Features.EngineeringSupervision.Tenders.Commands.Update;
using Application.Features.EngineeringSupervision.Tenders.Queries.GetAll;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Path = Domain.Enums.EngineeringSupervision.SupervisionTenderPath;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>ما تحتاجه صفحات التعاقد: اكتمال الطلب ومن ينتظره، وحقلا الإعلان، وسعر الصرف من الترسية، وفلاتر اللوحة وأعدادها</summary>
public sealed class SupervisionTenderDetailsTests : IDisposable
{
    private const int Approver = 62;
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static async Task<string> Refused(Func<Task> run) => (await Assert.ThrowsAsync<InvalidOperationException>(run)).Message;

    private async Task<List<SupervisionWaitingDto>> Waiting() => (await _w.As(Head, new GetSupervisionWaitingQuery(new SupervisionWaitingFilterDto()))).Items.ToList();

    [Fact]
    public async Task An_incomplete_request_waits_for_its_preparer_and_a_complete_one_for_the_approver()
    {
        _w.AddUser(Approver, Branch, "معتمد", SupervisionPermissions.ApproveTender);
        int Told() => _w.NotesOf(Approver).Count(n => n.Type == NotificationType.SupervisionTenderStep);
        var project = await _w.Open();
        var form = TenderForm(project.Id);
        form.ReservationNumber = null;
        var tender = await _w.AddTender(form);
        Assert.Equal((null, false, 0), (tender.ReadyAt, tender.CanApprove, Told()));
        var row = Assert.Single(await Waiting());
        Assert.Equal(((int)SupervisionWaitingStep.Completion, "استكمال الطلب", Head), (row.Step, row.StepName, Assert.Single(row.Responsible).UserId));

        // اكتمل: مرة واحدة، ومهلة المعتمد من يوم اكتماله لا من يوم كتابته
        _w.SetTenderSince(tender.Id, 9);
        form.ReservationNumber = "ح-12";
        tender = await _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form));
        Assert.Equal((DateTime.Today, 1), (tender.ReadyAt!.Value.Date, Told()));
        row = Assert.Single(await Waiting());
        Assert.Equal((SupervisionWaitingStep.Approval, 0, false), ((SupervisionWaitingStep)row.Step, row.Days, row.IsLate));
        Assert.Contains(row.Responsible, r => r.UserId == Approver);
        form.Title = "عنوان آخر";
        tender = await _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form));
        Assert.Equal(1, Told());

        // أعاده المعتمد: ينتظر من أعدّه حتى يحفظه من جديد
        await _w.As(Head, new ApproveSupervisionTenderCommand(tender.Id, new SupervisionStepDto()));
        tender = await _w.As(Head, new ReturnSupervisionTenderCommand(tender.Id, new SupervisionTenderCloseDto { Reason = "بند ناقص" }));
        Assert.Equal((null, true), (tender.ReadyAt, tender.CanApprove));
        Assert.Equal((int)SupervisionWaitingStep.Completion, Assert.Single(await Waiting()).Step);
        await _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form));
        Assert.Equal((2, (int)SupervisionWaitingStep.Approval), (Told(), Assert.Single(await Waiting()).Step));

        // والطلب الكامل من أول حفظ يُخبر به فوراً، وكذلك المعاد طرحه
        var whole = await _w.AddTender(TenderForm(project.Id));
        Assert.Equal((true, 3), (whole.ReadyAt != null, Told()));
        await _w.As(Head, new CancelSupervisionTenderCommand(whole.Id, new SupervisionTenderCloseDto { Reason = "أُجّل" }));
        Assert.NotNull((await _w.As(Head, new RetenderSupervisionTenderCommand(whole.Id, new SupervisionStepDto()))).ReadyAt);
        Assert.Equal(4, Told());
    }

    [Fact]
    public async Task The_announcement_carries_its_scope_and_whom_to_ask()
    {
        var project = await _w.Open();
        var form = TenderForm(project.Id);
        (form.Scope, form.InquiryContact) = (" حفر وصب ورصف ", "م. سامر - 0999");
        var tender = await _w.AddTender(form);
        Assert.Equal(("حفر وصب ورصف", "م. سامر - 0999", 15), (tender.Scope, tender.InquiryContact, tender.MinAnnouncementDays));
        form.Scope = "حفر وصب";
        await _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form));
        Assert.Contains("نطاق الأعمال: تغيّر", _w.LogOf(SupervisionEntityType.Tender, tender.Id).Last().Details);
        form.Scope = new string('س', 4_001);
        await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form)));

        // عند الإعلان: فارغة تبقى كما كُتبت في الطلب، والمكتوبة تحل محلها
        await _w.As(Head, new ApproveSupervisionTenderCommand(tender.Id, new SupervisionStepDto()));
        var announced = await _w.As(Head, new AnnounceSupervisionTenderCommand(tender.Id, new SupervisionTenderAnnounceDto { OpensAt = Day(0), ClosesAt = Day(20) }));
        Assert.Equal("م. سامر - 0999", announced.InquiryContact);
        var other = await _w.AddTender(TenderForm(project.Id));
        await _w.As(Head, new ApproveSupervisionTenderCommand(other.Id, new SupervisionStepDto()));
        other = await _w.As(Head, new AnnounceSupervisionTenderCommand(other.Id, new SupervisionTenderAnnounceDto { OpensAt = Day(0), ClosesAt = Day(20), InquiryContact = "ديوان الفرع" }));
        Assert.Equal((null, "ديوان الفرع"), (other.Scope, other.InquiryContact));

        await _w.As(Head, new CancelSupervisionTenderCommand(tender.Id, new SupervisionTenderCloseDto { Reason = "أُجّل" }));
        var again = await _w.As(Head, new RetenderSupervisionTenderCommand(tender.Id, new SupervisionStepDto()));
        Assert.Equal(("حفر وصب", "م. سامر - 0999"), (again.Scope, again.InquiryContact));

        // المباشر بلا أقل مدة، والقائمة لا تحملها
        Assert.Equal(0, (await _w.AddTender(TenderForm(project.Id, Path.Direct))).MinAnnouncementDays);
        Assert.All((await _w.As(Head, new GetSupervisionTendersQuery(new SupervisionTenderFilterDto()))).Items, t => Assert.Null(t.MinAnnouncementDays));
    }

    [Fact]
    public async Task A_dollar_award_takes_its_rate_with_the_contract()
    {
        await _w.AddOpeningCommittees();
        var project = await _w.Open();
        var form = TenderForm(project.Id);
        form.Scope = "رصف 200 م";
        var (tender, _, _) = await _w.Awarded(form);
        Task<SupervisionContractDto> Create(int id, decimal? rate) => _w.As(Head, new CreateSupervisionTenderContractCommand(id, new SupervisionTenderContractFormDto { UsdToSypRate = rate }));
        await Assert.ThrowsAsync<ValidationException>(() => Create(tender.Id, 0));
        var contract = await Create(tender.Id, 11_500);
        Assert.Equal((11_500m, "رصف 200 م", 9_000m), (contract.UsdToSypRate, contract.Scope, contract.Value));

        form = TenderForm(project.Id);
        form.Currency = (int)SupervisionCurrency.Syp;
        (tender, _, _) = await _w.Awarded(form);
        Assert.Contains("بالدولار", await Refused(() => Create(tender.Id, 11_500)));
        Assert.Null((await Create(tender.Id, null)).UsdToSypRate);
    }

    [Fact]
    public async Task A_dashboard_alone_opens_the_lists_of_its_filters()
    {
        const int chief = 63, clerk = 64;
        _w.AddUser(chief, Branch, "رئيس التعاقد", SupervisionPermissions.ViewContractingDashboard);
        _w.AddUser(clerk, null, "بلا فرع", SupervisionPermissions.ViewContractingDashboard);
        var project = await _w.Open();
        await _w.AddContractor("شركة النور");
        async Task<List<string>> Codes(int user, string? search = null, int? branch = null) =>
            (await _w.As(user, new GetSupervisionProjectOptionsQuery(search, branch))).Select(p => p.Code).ToList();
        var option = Assert.Single(await _w.As(chief, new GetSupervisionProjectOptionsQuery(null, null)));
        Assert.Equal((project.Id, project.Code, project.Name, Branch, SupervisionRules.Name(SupervisionProjectStatus.Running)), (option.Id, option.Code, option.Name, option.BranchId, option.StatusName));
        Assert.Equal([project.Code], await Codes(chief, "طريق"));
        Assert.Equal([project.Code], await Codes(chief, project.Code));
        Assert.Empty(await Codes(chief, "لا شيء"));
        Assert.Empty(await Codes(Stranger));
        Assert.Empty(await Codes(clerk));
        Assert.Equal([project.Code], await Codes(Organization, branch: Branch));
        Assert.Empty(await Codes(Organization, branch: OtherBranch));
        Assert.Single(await _w.As(chief, new GetSupervisionContractorOptionsQuery("النور")));
        string[] any = [.. Application.Common.AppPermissions.AnyOf["AnySupervisionProjectPick"]];
        Assert.Contains("ViewSupervisionIndicators", any);
        foreach (var policy in new[] { "AnySupervisionView", "AnySupervisionContractorPick" })
            Assert.Contains("ViewSupervisionContractingDashboard", Application.Common.AppPermissions.AnyOf[policy]);
    }

    [Fact]
    public async Task The_guarantee_list_matches_every_number_of_the_dashboard()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        await _w.AddGuarantee(contract.Id, 100, Day(5));
        await _w.AddGuarantee(contract.Id, 200, Day(-1));
        await _w.AddGuarantee(contract.Id, 300);
        var finished = await _w.AddContract(project.Id);
        await _w.AddGuarantee(finished.Id, 400, Day(90));
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == finished.Id).Status = SupervisionContractStatus.FinallyAccepted);
        var tender = await _w.Announce(TenderForm(project.Id));
        await _w.InitialGuarantee((await _w.AddBid(tender.Id, "أ")).Id, 50);
        var withdrawn = await _w.AddBid(tender.Id, "ب");
        await _w.InitialGuarantee(withdrawn.Id, 60);
        await _w.InitialGuarantee((await _w.AddBid(tender.Id, "ج")).Id, 70, SupervisionCurrency.Syp);
        _w.Change(db => db.SupervisionBids.Single(b => b.Id == withdrawn.Id).Status = SupervisionBidStatus.Withdrawn);

        var dashboard = await _w.As(Head, new GetSupervisionContractingDashboardQuery(null, 30));
        Assert.Equal(3, dashboard.Guarantees.Count);
        async Task<int> Count(SupervisionGuaranteeSummaryDto line, Action<SupervisionGuaranteeFilterDto> more)
        {
            var filter = new SupervisionGuaranteeFilterDto { Kind = line.Kind, Currency = line.Currency, Status = (int)SupervisionGuaranteeStatus.Held };
            more(filter);
            return (await _w.As(Head, new GetSupervisionGuaranteesQuery(filter))).TotalCount;
        }
        foreach (var line in dashboard.Guarantees)
        {
            Assert.Equal(line.HeldCount, await Count(line, _ => { }));
            Assert.Equal(line.ReleasableCount, await Count(line, f => f.Releasable = true));
            Assert.Equal(line.HeldCount - line.ReleasableCount, await Count(line, f => f.Releasable = false));
            Assert.Equal(line.ExpiredCount, await Count(line, f => f.Expired = true));
            Assert.Equal(line.ExpiringCount, await Count(line, f => (f.Expired, f.ExpiringWithinDays) = (false, 30)));
        }
        Assert.Equal((2, 1, 1), (dashboard.Guarantees.Sum(g => g.ReleasableCount), dashboard.Guarantees.Sum(g => g.ExpiredCount), dashboard.Guarantees.Sum(g => g.ExpiringCount)));
    }

    [Fact]
    public async Task Missed_dates_never_hide_the_coming_ones()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        for (var i = 1; i <= 53; i++) await _w.AddGuarantee(contract.Id, i, Day(3));
        _w.Change(db =>
        {
            foreach (var guarantee in db.SupervisionGuarantees.Where(g => g.Amount < 53)) guarantee.ExpiryDate = Day(-(int)guarantee.Amount);
        });
        var dashboard = await _w.As(Head, new GetSupervisionContractingDashboardQuery(null, 30));
        Assert.Equal((53, 52, 51), (dashboard.DeadlinesTotal, dashboard.OverdueDeadlines, dashboard.Deadlines.Count));
        Assert.Equal((-52, 3), (dashboard.Deadlines[0].DaysLeft, dashboard.Deadlines[^1].DaysLeft));
    }

    [Fact]
    public void Completion_comes_first_in_every_list_of_steps() =>
        Assert.Equal((SupervisionWaitingStep.Completion, Enum.GetValues<SupervisionWaitingStep>().Length), (SupervisionWaitingRules.Steps.First(), SupervisionWaitingRules.Steps.Count()));
}
