using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Acceptances.Queries.GetCommittees;
using Application.Features.EngineeringSupervision.Acceptances.Queries.GetProgress;
using Application.Features.EngineeringSupervision.Penalties.Commands.Create;
using Application.Features.EngineeringSupervision.PriceMatches.Commands.Create;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetPick;
using Application.Features.EngineeringSupervision.TenderSessions.Queries.GetCommittees;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using ContractStatus = Domain.Enums.EngineeringSupervision.SupervisionContractStatus;
using Kind = Domain.Enums.EngineeringSupervision.SupervisionDocumentKind;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>خطوات الاستلام لا تعرض إضافةً يرفضها الخادم، وتقول السبب نفسه؛ وقوائم الاختيار لمن يُعدّ الوثيقة بلا صلاحية العرض</summary>
public sealed class SupervisionCreateGuardsTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionCreateGuardsTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    private async Task<SupervisionAcceptanceStepDto> Step(int contractId, Kind kind, int user = Head) =>
        (await _w.As(user, new GetSupervisionAcceptanceProgressQuery(contractId))).Steps.Single(s => s.Kind == (int)kind);

    private Task Create(int contractId, Kind kind) => kind switch
    {
        Kind.PriceMatch => _w.As(Head, new CreateSupervisionPriceMatchCommand(new SupervisionPriceMatchFormDto { ContractId = contractId, DocumentDate = Day(0) })),
        Kind.PenaltyLetter => _w.As(Head, new CreateSupervisionPenaltyCommand(new SupervisionPenaltyFormDto { ContractId = contractId, DocumentDate = Day(0) })),
        _ => _w.AddAcceptance(AcceptanceForm(contractId, Day(0), kind))
    };

    /// <summary>الخطوة ممنوعة، وسببها هو ما يرفض به الخادم الحفظ حرفاً بحرف</summary>
    private async Task Blocked(int contractId, Kind kind, string reason)
    {
        var step = await Step(contractId, kind);
        Assert.False(step.CanCreate);
        Assert.StartsWith(reason, step.BlockedReason, StringComparison.Ordinal);
        Assert.Equal(step.BlockedReason, (await Assert.ThrowsAsync<InvalidOperationException>(() => Create(contractId, kind))).Message);
    }

    private async Task Open(int contractId, Kind kind)
    {
        var step = await Step(contractId, kind);
        Assert.Equal((true, null), (step.CanCreate, step.BlockedReason));
        await Create(contractId, kind);
    }

    [Fact]
    public async Task A_price_match_waits_for_an_archived_report_and_a_contract_with_items()
    {
        var project = await _w.Open();
        var bare = await _w.AddEnded(project.Id);
        await Blocked(bare.Id, Kind.PriceMatch, "لا تقرير كميات مؤرشف");

        var contract = await _w.AddEnded(project.Id, items: Item("1", 100, 10));
        var line = contract.Items.Single().Id;
        var draft = await _w.AddQuantities(QuantityForm(contract.Id, Day(-60), Day(-50), (line, 40)));
        await Blocked(contract.Id, Kind.PriceMatch, "لا تقرير كميات مؤرشف");   // المسودة لا تكفي
        await _w.Archive(draft.Document.Id);
        await Open(contract.Id, Kind.PriceMatch);

        // عقد بلا بنود وله محضر مؤرشف
        var report = await _w.AddQuantities(QuantityForm(bare.Id, Day(-60), Day(-50)));
        await _w.Archive(report.Document.Id);
        await Blocked(bare.Id, Kind.PriceMatch, "العقد بلا بنود");
    }

    [Fact]
    public async Task An_acceptance_waits_for_the_order_of_its_committee()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id);
        await Blocked(contract.Id, Kind.ProvisionalAcceptance, "لا قرار تشكيل");
        await Blocked(contract.Id, Kind.FinalAcceptance, "لم يُستلم العقد مؤقتاً");   // مرحلة العقد أولاً
        await _w.AddDocument(CommitteeForm(project.Id, contract.Id));                    // المسودة تكفي للإعداد لا للإرسال
        await Open(contract.Id, Kind.ProvisionalAcceptance);

        var accepted = await _w.AddAccepted(project.Id);
        await Blocked(accepted.Id, Kind.FinalAcceptance, "لا قرار تشكيل");
        await _w.AddDocument(CommitteeForm(project.Id, accepted.Id, Kind.FinalCommittee));
        await Open(accepted.Id, Kind.FinalAcceptance);
    }

    [Fact]
    public async Task A_penalty_letter_needs_a_delay_that_counts_and_terms_that_fine_it()
    {
        var project = await _w.Open();
        await Blocked((await _w.AddEnded(project.Id, 80, 20)).Id, Kind.PenaltyLetter, "لا تأخير في هذا العقد");

        var late = await _w.AddEnded(project.Id, 120, 10);   // 20 يوماً بعد التسعين
        void Terms(Action<Domain.Entities.EngineeringSupervision.SupervisionContract> set) => _w.Change(db => set(db.SupervisionContracts.Single(c => c.Id == late.Id)));
        var (daily, cap, end) = _w.Read(db => db.SupervisionContracts.Where(c => c.Id == late.Id).Select(c => new ValueTuple<decimal, decimal, DateTime?>(c.DailyPenaltyPercent, c.PenaltyCapPercent, c.ActualEndDate)).Single());
        Terms(c => c.DailyPenaltyPercent = 0);
        await Blocked(late.Id, Kind.PenaltyLetter, "شروط العقد بلا غرامة تأخير");
        Terms(c => (c.DailyPenaltyPercent, c.PenaltyCapPercent) = (daily, 0));
        await Blocked(late.Id, Kind.PenaltyLetter, "شروط العقد بلا غرامة تأخير");

        // تأخر يوماً واحداً هو جمعة
        var friday = Day(-1);
        while (friday.DayOfWeek != DayOfWeek.Friday) friday = friday.AddDays(-1);
        Terms(c => (c.PenaltyCapPercent, c.CommencementDate, c.ActualEndDate) = (cap, friday.AddDays(-91), friday));
        await Blocked(late.Id, Kind.PenaltyLetter, "كل أيام التأخير مبررة أو أيام جمعة");
        Terms(c => (c.CommencementDate, c.ActualEndDate) = (Day(-120), end));
        await Open(late.Id, Kind.PenaltyLetter);

        // المفسوخ بلا نهاية مسجّلة: تُكتب في الكتاب، فلا يُمنع
        var broken = await _w.AddRunning(project.Id, 120);
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == broken.Id).Status = ContractStatus.Terminated);
        Assert.True((await Step(broken.Id, Kind.PenaltyLetter)).CanCreate);
    }

    [Fact]
    public async Task A_closed_project_says_so_on_every_step_left()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id);
        _w.Change(db => db.SupervisionProjects.Single().Status = SupervisionProjectStatus.Completed);
        var steps = (await _w.As(Head, new GetSupervisionAcceptanceProgressQuery(contract.Id))).Steps;
        Assert.All(steps, s => Assert.False(s.CanCreate));
        Assert.All(steps.Where(s => !s.Done), s => Assert.StartsWith("المشروع مكتمل", s.BlockedReason, StringComparison.Ordinal));
        Assert.Null(steps.Single(s => s.Done).BlockedReason);

        // من لا يملك الإضافة: لا سبب، فالمانع صلاحيته
        _w.Change(db => db.SupervisionProjects.Single().Status = SupervisionProjectStatus.Running);
        var seen = await Step(contract.Id, Kind.ProvisionalCommittee, Follower);
        Assert.Equal((false, null), (seen.CanCreate, seen.BlockedReason));
    }

    // ════════════════════ الصلاحيات ════════════════════

    [Fact]
    public void Whoever_is_told_about_a_contract_may_open_its_steps()
    {
        string[] told =
        [
            // SupervisionArchiveNotices و SupervisionAlerts: كل من يصله إشعار يفتح عقداً
            SupervisionPermissions.EditContract, SupervisionPermissions.EditVisit, SupervisionPermissions.ViewQuantities, SupervisionPermissions.CreateQualityReport,
            SupervisionPermissions.CreateQuantityReport, SupervisionPermissions.CreatePriceMatch, SupervisionPermissions.CreateMaterialReport,
            SupervisionPermissions.CreateAcceptance, SupervisionPermissions.CreatePenalty, SupervisionPermissions.SignAsBranchHead, SupervisionPermissions.SignAsFinance,
            SupervisionPermissions.ChangeContractorStatus, SupervisionPermissions.DecideGuarantee,
            .. Enum.GetValues<SupervisionSignerRole>().Select(Application.Features.EngineeringSupervision.Approvals.SupervisionSigningRules.PermissionOf),
            SupervisionPermissions.SignAsMember
        ];
        Assert.Empty(told.Except(AppPermissions.AnyOf["AnySupervisionAcceptanceProgress"]));
        // كل اسم في السياسات صلاحية حقيقية
        Assert.Empty(AppPermissions.AnyOf.Where(p => p.Key.StartsWith("AnySupervision", StringComparison.Ordinal)).SelectMany(p => p.Value).Except(AppPermissions.All.Select(p => p.Name)));
    }

    // ════════════════════ قوائم الاختيار ════════════════════

    [Fact]
    public async Task The_archived_reports_are_offered_with_the_one_the_server_would_take()
    {
        _w.AddUser(20, Branch, "التسعير", SupervisionPermissions.CreatePriceMatch);
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, items: Item("1", 100, 10));
        var line = contract.Items.Single().Id;
        Task<List<SupervisionDocumentPickDto>> Pick(int user = 20) => _w.As(user, new GetSupervisionQuantityReportPickQuery(contract.Id));
        Assert.Empty(await Pick());

        var first = await _w.Measured(contract.Id, Day(-70), Day(-60), (line, 10));
        var second = await _w.Measured(contract.Id, Day(-59), Day(-50), (line, 20));
        await _w.AddQuantities(QuantityForm(contract.Id, Day(-49), Day(-40), (line, 5)));   // مسودة
        var items = await Pick();
        Assert.Equal([(second.Document.Id, true), (first.Document.Id, false)], items.Select(i => (i.Id, i.IsDefault)));
        Assert.Equal((second.Document.Number, "مؤرشفة", Day(-59), Day(-50), Day(-50), false),
            (items[0].Number, items[0].StatusName, items[0].PeriodFrom, items[0].PeriodTo, items[0].DocumentDate, items[0].IsFinal));
        var match = await _w.As(20, new CreateSupervisionPriceMatchCommand(new SupervisionPriceMatchFormDto { ContractId = contract.Id, DocumentDate = Day(0) }));
        Assert.Equal(second.Document.Id, match.QuantityReportId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Pick(Stranger));
    }

    [Fact]
    public async Task The_orders_of_the_committee_are_offered_to_whoever_writes_the_acceptance()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id);
        Task<List<SupervisionDocumentPickDto>> Pick(int kind = 45, int user = Head) => _w.As(user, new GetSupervisionAcceptanceCommitteesQuery(contract.Id, kind));
        var draft = await _w.AddDocument(CommitteeForm(project.Id, contract.Id));
        var signed = await _w.AddCommittee(project.Id, contract.Id);
        var later = await _w.AddDocument(CommitteeForm(project.Id, contract.Id));

        var items = await Pick();
        Assert.Equal([(signed.Id, true), (later.Id, false), (draft.Id, false)], items.Select(i => (i.Id, i.IsDefault)));
        Assert.Equal(((int)Kind.ProvisionalCommittee, signed.Number, "مؤرشفة", "مسودة"), (items[0].Kind, items[0].Number, items[0].StatusName, items[1].StatusName));
        Assert.Equal(signed.Id, (await _w.AddAcceptance(AcceptanceForm(contract.Id, Day(0)))).CommitteeDocumentId);
        Assert.Empty(await Pick(48));
        Assert.Contains("اختر نوع المحضر", (await Assert.ThrowsAsync<ValidationException>(() => Pick(40))).Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Pick(user: Stranger));
    }
}
