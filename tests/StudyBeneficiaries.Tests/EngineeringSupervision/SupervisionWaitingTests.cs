using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Dashboards;
using Application.Features.EngineeringSupervision.Dashboards.Queries.GetContracting;
using Application.Features.EngineeringSupervision.Dashboards.Queries.GetRequestingParties;
using Application.Features.EngineeringSupervision.Dashboards.Queries.GetWaiting;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Features.EngineeringSupervision.Tenders.Commands.Approve;
using Application.Features.EngineeringSupervision.Tenders.Commands.Cancel;
using Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract;
using Application.Features.EngineeringSupervision.Tenders.Commands.Fail;
using Application.Features.EngineeringSupervision.Tenders.Commands.Update;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>لوحة رئيس التعاقد: أين تقف كل معاملة وعند من ومنذ متى، والمواعيد القادمة، والتأمينات المحجوزة</summary>
public sealed class SupervisionWaitingTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private async Task<List<SupervisionWaitingDto>> Waiting(int user = Head, SupervisionWaitingFilterDto? filter = null) =>
        (await _w.As(user, new GetSupervisionWaitingQuery(filter ?? new SupervisionWaitingFilterDto()))).Items.ToList();

    private async Task<SupervisionWaitingDto> Row(SupervisionEntityType type, int id) => Assert.Single(await Waiting(), w => w.EntityType == (int)type && w.EntityId == id);

    private async Task<SupervisionWaitingStep> StepOf(int tenderId) => (SupervisionWaitingStep)(await Row(SupervisionEntityType.Tender, tenderId)).Step;

    private Task<SupervisionContractingDashboardDto> Dashboard(int user = Head, int? branch = null, int? days = null) =>
        _w.As(user, new GetSupervisionContractingDashboardQuery(branch, days));

    private void SetSince(int tenderId, int daysAgo) => _w.SetTenderSince(tenderId, daysAgo);

    // ════════════════════ الخطوات ════════════════════

    [Fact]
    public async Task A_public_tender_waits_at_each_step_until_its_contract_replaces_it()
    {
        await _w.AddOpeningCommittees();
        var project = await _w.Open();
        var tender = await _w.AddTender(TenderForm(project.Id));
        Assert.Equal(SupervisionWaitingStep.Approval, await StepOf(tender.Id));
        await _w.As(Head, new ApproveSupervisionTenderCommand(tender.Id, new SupervisionStepDto()));
        Assert.Equal(SupervisionWaitingStep.Announcement, await StepOf(tender.Id));

        // معلنة وتقديمها مفتوح: لا تنتظر أحداً؛ وانتهى التقديم: تنتظر الفتح منذ نهايته
        var open = await _w.Announce(TenderForm(project.Id), closesAt: Day(5));
        Assert.DoesNotContain(await Waiting(), w => w.EntityId == open.Id && w.EntityType == (int)SupervisionEntityType.Tender);
        var closed = await _w.Announce(TenderForm(project.Id));
        var row = await Row(SupervisionEntityType.Tender, closed.Id);
        Assert.Equal((SupervisionWaitingStep.Opening, Day(-3).AddHours(12), 3), ((SupervisionWaitingStep)row.Step, row.Since, row.Days));

        var (priced, cheap, dear) = await _w.Priced(TenderForm(project.Id));
        Assert.Equal(SupervisionWaitingStep.Evaluation, await StepOf(priced.Id));

        // محضر المالي عند من أعدّه، ثم عند عضوي لجنته معاً، ثم كتاب الترسية
        var session = await _w.AddSession(SessionForm(priced.Id, cheap.Id));
        row = await Row(SupervisionEntityType.Tender, priced.Id);
        Assert.Equal((SupervisionWaitingStep.Preparation, session.Document.Id, Head), ((SupervisionWaitingStep)row.Step, row.DocumentId, Assert.Single(row.Responsible).UserId));
        await _w.Submit(session.Document.Id);
        row = await Row(SupervisionEntityType.Tender, priced.Id);
        Assert.Equal(SupervisionWaitingStep.Signature, (SupervisionWaitingStep)row.Step);
        Assert.Equal([FinancialChair, FinancialSecond], row.Responsible.Select(r => r.UserId).Order());
        Assert.All(row.Responsible, r => Assert.False(string.IsNullOrEmpty(r.Capacity)));
        // وثيقة العملية لا تتكرر سطراً مستقلاً
        Assert.DoesNotContain(await Waiting(), w => w.EntityType == (int)SupervisionEntityType.Document);
        await _w.SignAll(session.Document.Id);
        Assert.Equal(SupervisionWaitingStep.Award, await StepOf(priced.Id));

        await _w.Approve((await _w.AddAward(AwardForm(priced.Id, reserve: dear.Id))).Document.Id);
        Assert.Equal(SupervisionWaitingStep.Notice, await StepOf(priced.Id));
        await _w.Notice(priced.Id);
        Assert.Equal(SupervisionWaitingStep.ContractCreation, await StepOf(priced.Id));

        // للعقد سطره، فلا تُعدّ العملية مرتين
        var contract = await _w.As(Head, new CreateSupervisionTenderContractCommand(priced.Id, new SupervisionTenderContractFormDto()));
        Assert.DoesNotContain(await Waiting(), w => w.EntityType == (int)SupervisionEntityType.Tender && w.EntityId == priced.Id);
        row = await Row(SupervisionEntityType.Contract, contract.Id);
        Assert.Equal((SupervisionWaitingStep.ContractSigning, priced.Id, "شركة النور"), ((SupervisionWaitingStep)row.Step, row.TenderId, row.ContractorName));
    }

    [Fact]
    public async Task A_contract_waits_until_it_starts_and_a_document_until_its_last_signature()
    {
        _w.AddSigners();
        var project = await _w.Open();
        var contract = await _w.AddCertified(project.Id, signedOn: -12);
        var row = await Row(SupervisionEntityType.Contract, contract.Id);
        Assert.Equal((SupervisionWaitingStep.Commencement, Day(-12), 12, true), ((SupervisionWaitingStep)row.Step, row.Since, row.Days, row.IsLate));

        var running = await _w.AddEnded(project.Id);
        Assert.DoesNotContain(await Waiting(), w => w.ContractId == running.Id);
        var order = await _w.As(Head, new Application.Features.EngineeringSupervision.Documents.Commands.Create.CreateSupervisionDocumentCommand(CommitteeForm(project.Id, running.Id)));
        // مسودة لم تُرسل: لا تنتظر توقيعاً
        Assert.DoesNotContain(await Waiting(), w => w.DocumentId == order.Id);
        await _w.Submit(order.Id);
        row = await Row(SupervisionEntityType.Document, order.Id);
        Assert.Equal((SupervisionWaitingStep.Signature, running.Id), ((SupervisionWaitingStep)row.Step, row.ContractId));
        Assert.Equal([Head, SignerOf(SupervisionSignerRole.BranchHead)], row.Responsible.Select(r => r.UserId).Order());
        Assert.All(row.Responsible, r => Assert.Equal(SupervisionRules.Name(SupervisionSignerRole.BranchHead), r.Capacity));
        await _w.SignAll(order.Id);
        Assert.DoesNotContain(await Waiting(), w => w.DocumentId == order.Id);
    }

    // ════════════════════ التعثر ════════════════════

    [Fact]
    public async Task Late_is_after_the_target_days_of_the_branch_and_the_oldest_comes_first()
    {
        var project = await _w.Open();
        var (first, second) = (await _w.AddTender(TenderForm(project.Id)), await _w.AddTender(TenderForm(project.Id)));
        SetSince(first.Id, 7);
        SetSince(second.Id, 8);
        Assert.Equal([(second.Id, 8, true), (first.Id, 7, false)], (await Waiting()).Select(w => (w.EntityId, w.Days, w.IsLate)));
        Assert.Equal(second.Id, Assert.Single(await Waiting(filter: new() { LateOnly = true })).EntityId);
        Assert.Empty(await Waiting(filter: new() { Step = (int)SupervisionWaitingStep.Opening }));

        // المهلة من إعدادات الفرع
        _w.Change(db => db.SupervisionSettings.Add(SupervisionRules.DefaultSettings(Branch)));
        _w.Change(db => db.SupervisionSettings.Single().StepTargetDays = 5);
        Assert.All(await Waiting(), w => Assert.Equal((5, true), (w.TargetDays, w.IsLate)));

        // مشروع معلّق: لا تُعدّ معاملاته متعثرة
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = (int)SupervisionProjectStatus.Suspended, Reason = "تأخر التمويل" }));
        Assert.Empty(await Waiting());
        Assert.Equal((2, 0), await Totals());

        async Task<(int, int)> Totals() => await Dashboard() is var d ? (d.TendersTotal, d.WaitingTotal) : default;
    }

    [Fact]
    public async Task The_status_date_moves_with_the_status_only()
    {
        var project = await _w.Open();
        var tender = await _w.AddTender(TenderForm(project.Id));
        Assert.Equal(DateTime.Today, tender.StatusSince.Date);
        SetSince(tender.Id, 9);
        var form = TenderForm(project.Id);
        form.Title = "عنوان آخر";
        form.RowVersion = (await _w.Tender(tender.Id)).RowVersion;
        Assert.Equal(Day(-9), (await _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form))).StatusSince);
        Assert.Equal(DateTime.Today, (await _w.As(Head, new ApproveSupervisionTenderCommand(tender.Id, new SupervisionStepDto()))).StatusSince.Date);

        // وبأثر وثيقة: أمر المباشرة ينقل العقد
        var contract = await _w.AddCertified(project.Id);
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).StatusSince = Day(-9));
        await _w.Archive((await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.Commencement, contract.Id, Day(-1)))).Id);
        Assert.Equal(DateTime.Today, (await _w.Contract(contract.Id)).StatusSince.Date);
    }

    // ════════════════════ سبب الإغلاق ════════════════════

    [Fact]
    public async Task The_closing_cause_is_chosen_or_taken_from_the_bids_and_never_from_the_prices()
    {
        await _w.AddOpeningCommittees();
        var project = await _w.Open();
        var none = await _w.Announce(TenderForm(project.Id));
        await _w.StartOpening(none.Id).ContinueWith(_ => { });   // لا عروض: لا يُفتح شيء
        var failed = await _w.As(Head, new FailSupervisionTenderCommand(none.Id, new SupervisionTenderCloseDto { Reason = "لم يصل عرض" }));
        Assert.Equal(((int)SupervisionTenderClosingCause.NoBids, SupervisionRules.Name(SupervisionTenderClosingCause.NoBids)), (failed.ClosingCause, failed.ClosingCauseName));

        // عرضان فوق التقدير: النظام لا يقول «الأسعار مرتفعة» من نفسه
        var (priced, cheap, dear) = await _w.Priced(TenderForm(project.Id));
        await _w.Price(cheap.Id, 90_000);
        await _w.Price(dear.Id, 95_000);
        failed = await _w.As(Head, new FailSupervisionTenderCommand(priced.Id, new SupervisionTenderCloseDto { Reason = "لا عرض مناسب" }));
        Assert.Equal((int)SupervisionTenderClosingCause.Other, failed.ClosingCause);

        var draft = await _w.AddTender(TenderForm(project.Id));
        await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new CancelSupervisionTenderCommand(draft.Id, new SupervisionTenderCloseDto { Reason = "س", Cause = 9 })));
        var cancelled = await _w.As(Head, new CancelSupervisionTenderCommand(draft.Id, new SupervisionTenderCloseDto { Reason = "انتفت الحاجة", Cause = (int)SupervisionTenderClosingCause.NotNeeded }));
        Assert.Equal((int)SupervisionTenderClosingCause.NotNeeded, cancelled.ClosingCause);
    }

    [Theory]
    [InlineData(SupervisionTenderClosingCause.NoBids, SupervisionTenderStatus.Receiving, SupervisionBidStatus.Withdrawn)]
    [InlineData(SupervisionTenderClosingCause.AllExcluded, SupervisionTenderStatus.DocumentsOpening, SupervisionBidStatus.Excluded, SupervisionBidStatus.Withdrawn)]
    [InlineData(SupervisionTenderClosingCause.SingleBid, SupervisionTenderStatus.DocumentsOpening, SupervisionBidStatus.Excluded, SupervisionBidStatus.Received)]
    [InlineData(SupervisionTenderClosingCause.Other, SupervisionTenderStatus.DocumentsOpening, SupervisionBidStatus.Received, SupervisionBidStatus.Received)]
    public void A_failure_without_a_chosen_cause_is_classified_by_the_number_of_bids(SupervisionTenderClosingCause expected, SupervisionTenderStatus status, params SupervisionBidStatus[] bids) =>
        Assert.Equal(expected, SupervisionTenderRules.FailureCause(new SupervisionTender { Status = status, Bids = [.. bids.Select(b => new SupervisionBid { Status = b })] }));

    // ════════════════════ المواعيد ════════════════════

    private static SupervisionTenderStageRow TenderRow(SupervisionTenderStatus status, DateTime? closes = null, int validity = 0, DateTime? objection = null, DateTime? award = null, int branch = 1) =>
        new(1, branch, 1, "E-1", "مشروع", SupervisionProjectStatus.Running, "TN-26-0001", "عملية", SupervisionTenderPath.Public, status, Day(-1), closes, validity, objection, award, Day(-5), Head, "رئيس");

    private static SupervisionHeldGuaranteeRow Held(DateTime? expiry, SupervisionContractStatus? contract = SupervisionContractStatus.Running, SupervisionTenderStatus? tender = null, SupervisionBidStatus? bid = null) =>
        new(1, 1, 1, "E-1", "مشروع", "شركة", SupervisionGuaranteeKind.Final, SupervisionGuaranteeForm.BankGuarantee, "ك-1", 100, SupervisionCurrency.Usd, expiry, contract, tender, bid);

    [Fact]
    public void Deadlines_count_down_within_the_horizon_and_keep_what_was_missed()
    {
        var now = Day(0).AddHours(10);
        List<(SupervisionDeadlineKind Kind, int Left, bool Overdue)> Of(SupervisionTenderStageRow[] tenders, SupervisionCommitteeValidityRow[] committees, params SupervisionHeldGuaranteeRow[] guarantees) =>
            SupervisionDeadlineRules.Build(tenders, committees, guarantees, [], now, 30).Select(d => ((SupervisionDeadlineKind)d.Kind, d.DaysLeft, d.IsOverdue)).ToList();

        // نهاية التقديم بساعتها: مضت اليوم
        Assert.Equal([(SupervisionDeadlineKind.BidsOpening, 0, true)], Of([TenderRow(SupervisionTenderStatus.Receiving, now.AddHours(-1), 30)], []));
        Assert.Equal([(SupervisionDeadlineKind.BidsOpening, 0, false)], Of([TenderRow(SupervisionTenderStatus.Receiving, now.AddHours(1), 30)], []));
        // بعد الترسية: مهلة الفائز والتزام العارضين
        Assert.Equal([(SupervisionDeadlineKind.WinnerDeadline, -2, true), (SupervisionDeadlineKind.OffersValidity, 20, false)],
            Of([TenderRow(SupervisionTenderStatus.Awarded, Day(-10), 30, award: Day(-2))], []));
        Assert.Equal([(SupervisionDeadlineKind.ObjectionEnd, 3, false)], Of([TenderRow(SupervisionTenderStatus.ObjectionPeriod, Day(-10), 0, objection: Day(3))], []));

        // لجنة منتهية: موعد فات إن كانت عملية في فرعها قد تحتاجها
        SupervisionCommitteeValidityRow expired = new(5, 1, SupervisionDocumentKind.TechnicalOpeningCommittee, "PC-1", Day(-4));
        Assert.Empty(Of([TenderRow(SupervisionTenderStatus.Awarded), TenderRow(SupervisionTenderStatus.Approved, branch: 2)], [expired]));
        Assert.Equal([(SupervisionDeadlineKind.CommitteeValidity, -4, true)], Of([TenderRow(SupervisionTenderStatus.Approved)], [expired]));

        // كفالة: القريبة والمنتهية، لا البعيدة ولا ما انتهت الحاجة إليه
        Assert.Equal([(SupervisionDeadlineKind.GuaranteeExpiry, -1, true), (SupervisionDeadlineKind.GuaranteeExpiry, 30, false)],
            Of([], [], Held(Day(30)), Held(Day(31)), Held(null), Held(Day(-1)), Held(Day(-1), SupervisionContractStatus.FinallyAccepted),
                Held(Day(1), null, SupervisionTenderStatus.Contracted, SupervisionBidStatus.NotAwarded)));
    }

    [Fact]
    public void A_warning_deadline_stays_thirty_days_after_it_passed()
    {
        static SupervisionWarningDeadlineRow Warning(int days) => new(100 + days, "CW-1", SupervisionWarningReason.Documents, "سلّم الوثائق", Day(days), 1, "ع-1", "عقد", "شركة", 1, null, 1, "E-1", "مشروع");
        var deadlines = SupervisionDeadlineRules.Build([], [], [], [Warning(-31), Warning(-30), Warning(0), Warning(30), Warning(31)], DateTime.Now, 30);
        Assert.Equal([(-30, true), (0, false), (30, false)], deadlines.Select(d => (d.DaysLeft, d.IsOverdue)));
        Assert.All(deadlines, d => Assert.Equal(((int)SupervisionDeadlineKind.WarningEnd, (int)SupervisionEntityType.Document, $"إنذار شركة: {SupervisionRules.Name(SupervisionWarningReason.Documents)}"), (d.Kind, d.EntityType, d.Title)));
    }

    [Fact]
    public void Held_guarantees_are_summed_by_kind_with_what_can_be_released()
    {
        var summary = Assert.Single(SupervisionDeadlineRules.Summary([Held(Day(5)), Held(Day(-1)), Held(Day(90)), Held(Day(-9), SupervisionContractStatus.Terminated)], DateTime.Today, 30));
        Assert.Equal((4, 400m, 1, 1, 1), (summary.HeldCount, summary.HeldAmount, summary.ExpiringCount, summary.ExpiredCount, summary.ReleasableCount));
    }

    // ════════════════════ اللوحة وحدودها ════════════════════

    [Fact]
    public async Task The_dashboard_counts_stages_deadlines_and_guarantees()
    {
        var project = await _w.Open();
        var draft = await _w.AddTender(TenderForm(project.Id));
        SetSince(draft.Id, 20);
        await _w.Announce(TenderForm(project.Id), closesAt: Day(4));
        var contract = await _w.AddCertified(project.Id);
        await _w.AddGuarantee(contract.Id, 500, Day(20));

        var d = await Dashboard();
        Assert.Equal(("الإشراف الهندسي", 30, 2, 1), (d.BranchName, d.HorizonDays, d.TendersTotal, d.ContractsTotal));
        Assert.Equal([SupervisionTenderStatus.Draft, SupervisionTenderStatus.Receiving], d.Tenders.Where(s => s.Count == 1).Select(s => (SupervisionTenderStatus)s.Status));
        Assert.Equal((2, 1), (d.WaitingTotal, d.LateTotal));
        Assert.Equal(draft.Id, Assert.Single(d.Stalled).EntityId);
        Assert.Equal((2, 0), (d.DeadlinesTotal, d.OverdueDeadlines));
        Assert.Equal((500m, 1), Assert.Single(d.Guarantees) is var g ? (g.HeldAmount, g.ExpiringCount) : default);
        Assert.Equal(1, (await Dashboard(days: 5)).DeadlinesTotal);
        await Assert.ThrowsAsync<ValidationException>(() => Dashboard(days: 0));
    }

    [Fact]
    public async Task Each_branch_sees_its_own_and_the_organization_chooses()
    {
        var project = await _w.Open();
        await _w.AddTender(TenderForm(project.Id));
        Assert.Empty(await Waiting(Stranger));
        Assert.Equal(0, (await Dashboard(Stranger)).TendersTotal);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Dashboard(branch: OtherBranch));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Waiting(filter: new() { BranchId = OtherBranch }));
        Assert.Empty(await _w.As(Stranger, new GetSupervisionRequestingPartiesQuery()));
        Assert.Equal(["فرع الإشراف"], await _w.As(Head, new GetSupervisionRequestingPartiesQuery()));

        var all = await Dashboard(Organization);
        Assert.Equal((null, null, 1), (all.BranchId, all.BranchName, all.TendersTotal));
        Assert.Equal(0, (await Dashboard(Organization, OtherBranch)).TendersTotal);
        Assert.Equal("الإشراف الهندسي", Assert.Single(await Waiting(Organization)).BranchName);
    }
}
