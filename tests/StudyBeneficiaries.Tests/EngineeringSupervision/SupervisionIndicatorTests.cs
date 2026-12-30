using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Indicators;
using Application.Features.EngineeringSupervision.Indicators.Queries.Get;
using Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>مؤشرات التعاقد: قيمة كل مؤشر في فترة مقارنةً بالتي قبلها</summary>
public sealed class SupervisionIndicatorTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static SupervisionIndicatorFilterDto Between(int from, int to = 0) => new() { From = Day(from), To = Day(to) };

    private Task<SupervisionIndicatorsDto> Get(SupervisionIndicatorFilterDto filter, int user = Head) => _w.As(user, new GetSupervisionIndicatorsQuery(filter));

    private static List<SupervisionIndicatorDto> All(SupervisionIndicatorsDto dto) => dto.Sections.SelectMany(s => s.Indicators).ToList();

    private static SupervisionIndicatorDto Of(SupervisionIndicatorsDto dto, string key) => Assert.Single(All(dto), i => i.Key == key);

    /// <summary>عملية أُرسيت بـ 9000 (تقديرها 10000 وسعرها السري 9600)، ووُقّع عقدها أمس</summary>
    private async Task<(int Project, int Contract, SupervisionTenderDto Tender, SupervisionBidDto Winner)> Contracted()
    {
        await _w.AddOpeningCommittees();
        var project = await _w.Open();
        var (tender, winner, _) = await _w.Awarded(TenderForm(project.Id));
        _w.Change(db => db.SupervisionTenders.Single(t => t.Id == tender.Id).SecretValue = 9_600);
        await _w.Notice(tender.Id);
        var contract = await _w.As(Head, new CreateSupervisionTenderContractCommand(tender.Id, new SupervisionTenderContractFormDto()));
        await _w.Sign(contract.Id);
        return (project.Id, contract.Id, tender, winner);
    }

    // ════════════════════ الفترة ════════════════════

    [Theory]
    [InlineData("2026-03-01", "2026-03-31", "2026-02-01", "2026-02-28")]   // شهر
    [InlineData("2026-04-01", "2026-06-30", "2026-01-01", "2026-03-31")]   // ربع
    [InlineData("2026-01-01", "2026-12-31", "2025-01-01", "2025-12-31")]   // سنة
    [InlineData("2026-03-10", "2026-03-19", "2026-02-28", "2026-03-09")]   // عشرة أيام
    [InlineData("2026-03-01", "2026-03-30", "2026-01-30", "2026-02-28")]   // شهر ناقص = أيام
    public void The_previous_period_is_the_same_months_or_the_same_days(string from, string to, string previousFrom, string previousTo) =>
        Assert.Equal(new SupervisionPeriod(DateTime.Parse(previousFrom), DateTime.Parse(previousTo)), new SupervisionPeriod(DateTime.Parse(from), DateTime.Parse(to)).Previous());

    [Fact]
    public async Task The_period_is_checked_and_defaults_to_the_current_month()
    {
        var dto = await Get(new());
        Assert.Equal(SupervisionPeriod.CurrentMonth(DateTime.Today), new SupervisionPeriod(dto.From, dto.To));
        Assert.Equal(["tenders", "contracts", "changes", "contractors", "documents", "performance"], dto.Sections.Select(s => s.Key));
        foreach (var wrong in new SupervisionIndicatorFilterDto[] { new() { From = Day(-5) }, Between(0, -1), Between(-SupervisionPeriod.MaxDays), new() { Path = 9 } })
            await Assert.ThrowsAsync<ValidationException>(() => Get(wrong));
        Assert.Equal(SupervisionPeriod.MaxDays, await Get(Between(1 - SupervisionPeriod.MaxDays)) is var longest ? new SupervisionPeriod(longest.From, longest.To).Days : 0);
    }

    [Theory]
    [InlineData(150, 100, 50)]
    [InlineData(50, 100, -50)]
    [InlineData(5, -10, 150)]   // من تجاوز إلى توفير
    [InlineData(5, 0, null)]
    [InlineData(null, 5, null)]
    public void Change_is_relative_to_the_previous_period(int? value, int? previous, int? expected) =>
        Assert.Equal(expected, SupervisionIndicatorRules.Change(value, previous));

    // ════════════════════ القيم ════════════════════

    [Fact]
    public async Task A_contracted_tender_is_counted_from_its_announcement_to_its_saving()
    {
        var (_, contract, tender, winner) = await Contracted();
        await _w.AddGuarantee(contract, 450, Day(10));
        var dto = await Get(Between(-40));
        decimal? Value(string key) => Of(dto, key).Value;

        Assert.Equal((1, 2, 2, 0, 1), (Value("announced"), Value("bidsReceived"), Value("bidsQualified"), Value("bidsExcluded"), Value("awarded")));
        Assert.Equal((1, 0, 9_000), (Value("signed"), Value("certified"), Value("signedValue")));
        Assert.Equal((1_000, 10m, 600, 6.3m), (Value("savingEstimate"), Value("savingEstimatePercent"), Value("savingSecret"), Value("savingSecretPercent")));
        Assert.Equal(((int?)SupervisionCurrency.Usd, "amount"), (Of(dto, "signedValue").Currency, Of(dto, "signedValue").Unit));
        Assert.Equal((2, 1), (Value("contractorsNew"), Value("contractorsContracted")));
        // محجوزة الآن: التأمين النهائي وحده، وينتهي قريباً
        Assert.Equal((1, 450, 1), (Value("guaranteesHeld"), Value("guaranteesHeldAmount"), Value("guaranteesExpiring")));
        Assert.True(Of(dto, "guaranteesHeld").IsSnapshot);
        // قرارا اللجنتين، ومحضران وكتاب ترسية وإخطار
        Assert.Equal((2, 4), (Value("committees"), Value("tenderPapers")));
        // آخر التقديم قبل 3 أيام، والترسية بعده بيومين، والتوقيع أمس
        Assert.Equal((2, 0), (Value("daysToAward"), Value("daysToSign")));
        Assert.Equal(0m, Value("returnedRate"));
        var paths = Assert.Single(Of(dto, "announced").Items);
        Assert.Equal((SupervisionRules.Name(SupervisionTenderPath.Public), 1m, 0m), (paths.Label, paths.Value, paths.Previous));

        // التقدير والسعر السري لمن يراهما وحدهما
        _w.AddUser(90, Branch, "بلا أسعار", SupervisionPermissions.ViewIndicators);
        var hidden = All(await Get(Between(-40), 90));
        Assert.DoesNotContain(hidden, i => i.Key.StartsWith("saving", StringComparison.Ordinal));
        Assert.Equal(9_000, hidden.Single(i => i.Key == "signedValue").Value);

        // الفترة التالية: كل ذلك في سابقتها
        var next = await Get(Between(1, 41));
        Assert.Equal((0m, 1m, -100m), Of(next, "signed") is var s ? (s.Value, s.Previous, s.ChangePercent) : default);
        Assert.Equal((0m, 9_000m), Of(next, "signedValue") is var v ? (v.Value, v.Previous) : default);
        Assert.Null(Of(next, "daysToAward").Value);

        // الفلاتر
        Assert.Equal(0, Of(await Get(Filter(f => f.Path = (int)SupervisionTenderPath.Direct)), "announced").Value);
        var bySupplier = await Get(Filter(f => f.ContractorId = winner.ContractorId));
        Assert.Equal((1, 1), (Of(bySupplier, "bidsReceived").Value, Of(bySupplier, "signed").Value));
        Assert.DoesNotContain(All(bySupplier), i => i.Key is "contractors" or "stalled");
        Assert.Equal(1, Of(await Get(Filter(f => f.RequestingParty = " فرع الإشراف ")), "announced").Value);
        Assert.Equal(0, Of(await Get(Filter(f => f.RequestingParty = "غيره")), "announced").Value);
        Assert.Equal(1, Of(await Get(Filter(f => f.ProjectId = tender.ProjectId)), "signed").Value);

        static SupervisionIndicatorFilterDto Filter(Action<SupervisionIndicatorFilterDto> set)
        {
            var filter = Between(-40);
            set(filter);
            return filter;
        }
    }

    [Fact]
    public async Task A_rejected_document_counts_as_returned()
    {
        _w.AddSigners();
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id);
        var order = await _w.AddDocument(CommitteeForm(project.Id, contract.Id));
        await _w.Submit(order.Id);
        var signature = Waiting(await _w.Header(order.Id)).Single();
        await _w.Decide(signature.Id, SignerOf(SupervisionSignerRole.BranchHead), SupervisionApprovalDecision.Rejected, "عضو ناقص");
        // أُعيدت ثم أُرسلت: وثيقة واحدة؛ وأخرى وُقّعت من أول مرة
        await _w.Submit(order.Id);
        Assert.Equal(100m, Of(await Get(Between(-1)), "returnedRate").Value);
        await _w.AddCommittee(project.Id, (await _w.AddEnded(project.Id)).Id);
        var rate = Of(await Get(Between(-1)), "returnedRate");
        Assert.Equal((50m, 2m, 1m), (rate.Value, rate.Items[0].Value, rate.Items[1].Value));
    }

    [Fact]
    public async Task Changes_annexes_and_warnings_are_counted_by_requester_and_reason()
    {
        _w.AddSigners();
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 30, Item("1", 100, 10), Item("2", 100, 10));   // 2000
        var form = ChangeForm(contract.Id, Line(contract.Items[0].Id, 45));
        form.ExtensionDays = 20;
        var order = await _w.Changed(form);
        form = ChangeForm(contract.Id, Line(contract.Items[1].Id, -10));
        form.RequestedBy = (int)SupervisionChangeRequester.Contractor;
        var second = await _w.Changed(form);
        form = ChangeForm(contract.Id);
        form.JustifiedDays = 5;
        await _w.Changed(form);
        await _w.AddChange(ChangeForm(contract.Id, Line(contract.Items[0].Id, 1)));   // مسودة لا تُعدّ
        foreach (var changed in new[] { order, second }) await _w.Approve((await _w.AddAnnex(changed.Document.Id)).Document.Id);
        await _w.Warned(WarningForm(contract.Id, SupervisionWarningReason.Documents));

        var dto = await Get(Between(-40));
        Assert.Equal((3m, 2m, 1m), Of(dto, "changeOrders") is var orders ? (orders.Value, orders.Items[0].Value, orders.Items[1].Value) : default);
        Assert.Equal((450m, 100m, 20m, 5m, 2m), (Of(dto, "changesIncrease").Value, Of(dto, "changesDecrease").Value, Of(dto, "changesExtension").Value, Of(dto, "changesJustified").Value, Of(dto, "annexes").Value));
        Assert.Equal((2_000m, 2_350m), (Of(dto, "signedValue").Value, Of(dto, "currentValue").Value));
        Assert.Equal((1m, true, false), Of(dto, "changesNearLimit") is var near ? (near.Value, near.IsSnapshot, near.HigherIsBetter) : default);
        Assert.Equal((1m, SupervisionRules.Name(SupervisionWarningReason.Documents)), Of(dto, "warnings") is var warnings ? (warnings.Value, warnings.Items.Single().Label) : default);
        // فترة قبلها، وفرع آخر
        dto = await Get(Between(-40, -5));
        Assert.Equal((0m, 0m, 0m), (Of(dto, "changeOrders").Value, Of(dto, "annexes").Value, Of(dto, "warnings").Value));
        dto = await Get(Between(-40), Stranger);
        Assert.Equal((0m, 0m, 0m, 0m), (Of(dto, "changeOrders").Value, Of(dto, "annexes").Value, Of(dto, "warnings").Value, Of(dto, "changesNearLimit").Value));
    }

    [Fact]
    public async Task Each_branch_has_its_own_indicators()
    {
        await Contracted();
        Assert.Equal(0, Of(await Get(Between(-40), Stranger), "signed").Value);
        // السجل مشترك بين الفروع
        Assert.Equal(2, Of(await Get(Between(-40), Stranger), "contractors").Value);
        var filter = Between(-40);
        filter.BranchId = OtherBranch;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(filter));
        Assert.Equal(0, Of(await Get(filter, Organization), "signed").Value);
        Assert.Equal(1, Of(await Get(Between(-40), Organization), "signed").Value);
    }
}
