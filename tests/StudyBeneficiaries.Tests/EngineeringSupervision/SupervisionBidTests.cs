using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Bids.Commands.Create;
using Application.Features.EngineeringSupervision.Bids.Commands.Delete;
using Application.Features.EngineeringSupervision.Bids.Commands.EnterPrice;
using Application.Features.EngineeringSupervision.Bids.Commands.Evaluate;
using Application.Features.EngineeringSupervision.Bids.Commands.ImportPrices;
using Application.Features.EngineeringSupervision.Bids.Commands.Update;
using Application.Features.EngineeringSupervision.Bids.Commands.Withdraw;
using Application.Features.EngineeringSupervision.Contractors.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Contractors.Commands.Delete;
using Application.Features.EngineeringSupervision.Tenders.Commands.SetSecretValue;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Path = Domain.Enums.EngineeringSupervision.SupervisionTenderPath;
using Phase = Domain.Enums.EngineeringSupervision.SupervisionTenderPhase;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>عروض المقاولين: سجل الاستلام والانسحاب، وتقييم المغلفات وبطاقة المتطلبات، والأسعار واستيرادها، والتأمين الأولي</summary>
public sealed class SupervisionBidTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static async Task<string> Refused(Func<Task> run) => (await Assert.ThrowsAsync<InvalidOperationException>(run)).Message;

    private Task<SupervisionBidDto> Withdraw(int id, bool withdraw = true, string? reason = "اعتذر") =>
        _w.As(Head, new WithdrawSupervisionBidCommand(id, new SupervisionBidWithdrawDto { Withdraw = withdraw, Reason = reason }));

    [Fact]
    public async Task The_register_takes_one_offer_per_contractor_within_the_period()
    {
        var tender = await _w.Announce(TenderForm((await _w.Open()).Id));
        var contractor = await _w.AddContractor("شركة النور");
        SupervisionBidFormDto Form(DateTime? at, int? contractorId = null) => new() { TenderId = tender.Id, ContractorId = contractorId ?? contractor.Id, ReceivedAt = at, DeliveredBy = " سائق " };
        Task<SupervisionBidDto> Add(SupervisionBidFormDto form) => _w.As(Head, new CreateSupervisionBidCommand(form));
        Assert.Contains("قبل بداية التقديم", await Refused(() => Add(Form(Day(-21)))));
        Assert.Contains("وصل العرض بعد نهاية التقديم", await Refused(() => Add(Form(null))));   // الآن، وقد انتهى
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Add(Form(Day(-10), 999)));
        await _w.As(Head, new ChangeSupervisionContractorStatusCommand(contractor.Id, new SupervisionContractorStatusFormDto { Status = (int)SupervisionContractorStatus.Suspended, Reason = "تأخر", Until = Day(30) }));
        Assert.Contains("شركة النور", await Refused(() => Add(Form(Day(-10)))));
        await _w.As(Head, new ChangeSupervisionContractorStatusCommand(contractor.Id, new SupervisionContractorStatusFormDto { Status = (int)SupervisionContractorStatus.Active, Reason = "سُوّي" }));

        var bid = await Add(Form(Day(-10)));
        Assert.Equal((1, "مستلم", "سائق", true, true, true), (bid.Sequence, bid.StatusName, bid.DeliveredBy, bid.CanEdit, bid.CanDelete, bid.CanWithdraw));
        Assert.Contains("لكل مقاول عرض واحد", await Refused(() => Add(Form(Day(-9)))));
        Assert.Contains("عقود أو عروض", await Refused(() => _w.As(Head, new DeleteSupervisionContractorCommand(contractor.Id))));
        var other = await _w.AddBid(tender.Id, "شركة الأمل");
        Assert.Equal((2, 2), (other.Sequence, (await _w.Tender(tender.Id)).BidsCount));

        // تصحيح السطر: ينتقل إلى مقاول آخر ما دام بلا تأمين ولا مرفقات
        var third = await _w.AddContractor("شركة البيان");
        Assert.Contains("لكل مقاول عرض واحد", await Refused(() => _w.As(Head, new UpdateSupervisionBidCommand(bid.Id, Form(Day(-10), other.ContractorId)))));
        Assert.Equal("شركة البيان", (await _w.As(Head, new UpdateSupervisionBidCommand(bid.Id, Form(Day(-10), third.Id)))).ContractorName);
        await _w.InitialGuarantee(bid.Id, 100);
        Assert.Contains("لا يُنقل إلى مقاول آخر", await Refused(() => _w.As(Head, new UpdateSupervisionBidCommand(bid.Id, Form(Day(-10))))));
        Assert.Contains("سجّل انسحابه", await Refused(() => _w.As(Head, new DeleteSupervisionBidCommand(bid.Id))));

        await Assert.ThrowsAsync<ValidationException>(() => Withdraw(bid.Id, reason: null));
        Assert.Equal(("منسحب", "اعتذر", true), ((await Withdraw(bid.Id)).StatusName, (await _w.Bid(bid.Id)).ExclusionReason, (await _w.Bid(bid.Id)).CanUndoWithdraw));
        Assert.Contains("تراجع عن انسحابه", await Refused(() => Add(Form(Day(-9), third.Id))));
        Assert.Equal("مستلم", (await Withdraw(bid.Id, false)).StatusName);
        Assert.Contains("ليس منسحباً", await Refused(() => Withdraw(bid.Id, false)));

        await _w.As(Head, new DeleteSupervisionBidCommand(other.Id));
        await _w.StartOpening(tender.Id);
        Assert.Contains("ما دام الاستلام مفتوحاً", await Refused(() => Add(Form(Day(-9), other.ContractorId))));
        Assert.Contains("ما دام الاستلام مفتوحاً", await Refused(() => _w.As(Head, new UpdateSupervisionBidCommand(bid.Id, Form(Day(-9), third.Id)))));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Bid(bid.Id, Stranger));
    }

    [Fact]
    public async Task Documents_are_scored_fully_and_the_result_is_computed()
    {
        var form = TenderForm((await _w.Open()).Id);
        form.InitialGuaranteeAmount = 500;
        var tender = await _w.Announce(form);
        var (good, poor, bare) = (await _w.AddBid(tender.Id, "النور"), await _w.AddBid(tender.Id, "الأمل"), await _w.AddBid(tender.Id, "البيان"));
        await _w.InitialGuarantee(good.Id, 500);
        await _w.InitialGuarantee(poor.Id, 0, form: SupervisionGuaranteeForm.Exemption);
        Assert.Contains("لم يُقدَّم التأمين الأولي المطلوب", (await _w.Bid(bare.Id)).Warnings);
        Assert.Contains("تُقيَّم الوثائق", await Refused(() => _w.Score(good.Id, Phase.Documents)));   // الاستلام مفتوح
        await _w.StartOpening(tender.Id);

        Task<SupervisionBidDto> Evaluate(int bid, params SupervisionBidScoreFormDto[] scores) =>
            _w.As(Head, new EvaluateSupervisionBidCommand(bid, Phase.Documents, new SupervisionBidEvaluationDto { Scores = [.. scores] }));
        var criteria = tender.Criteria;
        Assert.Contains("معايير بلا علامة: 6", await Refused(() => Evaluate(good.Id, new SupervisionBidScoreFormDto { CriterionId = criteria[0].Id, Score = 5 })));
        Assert.Contains("أكبر من القصوى (10)", await Refused(() => Evaluate(good.Id, new SupervisionBidScoreFormDto { CriterionId = criteria[0].Id, Score = 11 })));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Evaluate(good.Id, new SupervisionBidScoreFormDto { CriterionId = 9999, Score = 1 }));

        var first = await _w.Bid(good.Id);
        Assert.Equal(9, first.Checklist.Count);   // بطاقة متطلبات المقاول
        var evaluated = await _w.As(Head, new EvaluateSupervisionBidCommand(good.Id, Phase.Documents, new SupervisionBidEvaluationDto
        {
            Scores = criteria.Select(c => new SupervisionBidScoreFormDto { CriterionId = c.Id, Score = c.MaxScore, Note = "كامل" }).ToList(),
            Answers = [new() { ItemId = first.Checklist[0].ItemId, IsAvailable = true }, new() { ItemId = first.Checklist[1].ItemId, IsAvailable = false, Note = "منتهية" }]
        }));
        Assert.Equal((100m, "مؤهل", null), (evaluated.DocsScore, evaluated.StatusName, evaluated.ExclusionReason));
        Assert.Equal([true, false, null], evaluated.Checklist.Take(3).Select(c => c.IsAvailable));
        Assert.All(evaluated.Scores.Where(s => s.Phase == 1), s => Assert.Equal("كامل", s.Note));

        Assert.Equal((50m, "مستبعد", "علامته 50 أقل من حد النجاح 60"), await Outcome(_w.Score(poor.Id, Phase.Documents, 0.5m)));
        Assert.Equal((100m, "مستبعد", "لم يُقدَّم التأمين الأولي المطلوب"), await Outcome(_w.Score(bare.Id, Phase.Documents)));
        Assert.Equal((100m, "مؤهل", null), await Outcome(_w.Score(poor.Id, Phase.Documents)));   // يُعاد التقييم متى لزم
        var card = criteria.Select(c => new SupervisionBidScoreFormDto { CriterionId = c.Id, Score = c.IsMandatory ? 0 : c.MaxScore }).ToArray();
        Assert.Contains("شرط لازم غير متوفر", (await Evaluate(poor.Id, card)).ExclusionReason);
        // سبب تكتبه اللجنة يكفي بلا علامات كاملة
        Assert.Equal("وثيقة مزورة", (await _w.As(Head, new EvaluateSupervisionBidCommand(bare.Id, Phase.Documents, new SupervisionBidEvaluationDto { ExclusionReason = "وثيقة مزورة" }))).ExclusionReason);
        Assert.Contains("تقيّم", (await Refused(() => _w.Score(good.Id, Phase.Technical))) + " تقيّم");
        Assert.Contains("عرض وحيد ينافس", string.Join('\n', (await _w.Tender(tender.Id)).Warnings));

        static async Task<(decimal?, string, string?)> Outcome(Task<SupervisionBidDto> bid) => ((await bid).DocsScore, (await bid).StatusName, (await bid).ExclusionReason);
    }

    [Fact]
    public async Task Prices_are_total_or_for_every_item_and_ranked()
    {
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1.1", 10, 5), ("1.2", 20, 7));
        var form = TenderForm(project.Id, Path.Direct);
        form.Items = [new() { BoqItemId = boq.Items[0].Id, Quantity = 10 }, new() { BoqItemId = boq.Items[1].Id, Quantity = 20 }];
        var tender = await _w.Announce(form);
        var (a, b) = (await _w.AddBid(tender.Id, "النور"), await _w.AddBid(tender.Id, "الأمل"));
        var started = await _w.StartOpening(tender.Id);
        Assert.Equal(("فتح المالي والتنسيب", (int?)Phase.Financial), (started.StatusName, started.CanAddSession));   // المباشر بلا وثائق

        Task<SupervisionBidDto> Enter(int bid, decimal? price, params (int Item, decimal Unit)[] items) => _w.As(Head, new EnterSupervisionBidPriceCommand(bid, new SupervisionBidPriceFormDto
        {
            Price = price, DurationDays = 70, Items = items.Select(i => new SupervisionBidPriceItemFormDto { BoqItemId = i.Item, UnitPrice = i.Unit }).ToList()
        }));
        var (one, two) = (boq.Items[0].Id, boq.Items[1].Id);
        Assert.Contains("بنود بلا سعر: 1", await Refused(() => Enter(a.Id, null, (one, 5))));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Enter(a.Id, null, (one, 5), (9999, 1)));
        Assert.Contains("سعر العرض صفر", await Refused(() => Enter(a.Id, null, (one, 0), (two, 0))));
        var priced = await Enter(a.Id, null, (one, 5), (two, 10));
        Assert.Equal((250m, 250m, 1, 100m), (priced.Price, priced.ItemsTotal, priced.Rank, priced.FinancialPercent));
        Assert.Equal([50m, 200m], priced.Prices.Select(p => p.Total));
        Assert.Contains(priced.Warnings, x => x.Contains("أطول من المطلوب"));
        priced = await Enter(a.Id, 240, (one, 5), (two, 10));
        Assert.Contains(priced.Warnings, x => x.Contains("لا يساوي مجموع بنوده (250)"));

        Assert.Equal((200m, 1), ((await _w.Price(b.Id, 200)).Price, (await _w.Bid(b.Id)).Rank));
        Assert.Equal((2, 83.33m, 2.4m), ((await _w.Bid(a.Id)).Rank, (await _w.Bid(a.Id)).FinancialPercent, (await _w.Bid(a.Id)).PercentOfEstimate));
        Assert.Contains("بعد معرفتها", await Refused(() => _w.As(Head, new SetSupervisionTenderSecretValueCommand(tender.Id, new SupervisionTenderSecretValueDto { Value = 1 }))));

        // مسح السعر، ثم الاستيراد
        Assert.Null((await Enter(a.Id, null)).Price);
        Task<SupervisionItemsImportReportDto> Import(bool dryRun, params object?[][] rows) => _w.As(Head, new ImportSupervisionBidPricesCommand(a.Id, ItemsFile.With(rows), dryRun));
        var preview = await Import(true, ["1.1", null, null, "م3", 12, 6], ["7", null, "غريب", "م3", 1, 1]);
        Assert.Equal((2, 1, 60m), (preview.Total, preview.Valid, preview.Amount));
        Assert.Contains("الكمية في الملف 12 والمطروح 10", preview.Rows[0].Message);
        Assert.Contains("غير موجود في البنود المطروحة", preview.Rows[1].Message);
        Assert.Contains("بند مطروح غير موجود في الملف", preview.Rows[2].Message);
        await Assert.ThrowsAnyAsync<Exception>(() => Import(false, ["1.1", null, null, "م3", 10, 6]));
        Assert.Contains("السعر الإفرادي مطلوب", (await Import(true, ["1.1", null, null, "م3", 10, null], ["1.2", null, null, "م3", 20, 1])).Rows[0].Message);
        Assert.Equal(260m, (await Import(false, ["1.1", null, null, "م3", 10, 6], ["1.2", null, null, "م3", 20, 10])).Amount);
        Assert.Equal((260m, 70), ((await _w.Bid(a.Id)).Price, (await _w.Bid(a.Id)).DurationDays));
        await _w.Price(a.Id, 255);   // بلا أسعار بنود: null = بلا تغيير
        await Import(false, ["1.1", null, null, "م3", 10, 5], ["1.2", null, null, "م3", 20, 10]);
        Assert.Equal((255m, 250m), ((await _w.Bid(a.Id)).Price, (await _w.Bid(a.Id)).ItemsTotal));   // السعر الإجمالي المكتوب يبقى
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new EnterSupervisionBidPriceCommand(a.Id, new SupervisionBidPriceFormDto { Price = 1 })));
    }

    [Fact]
    public async Task An_initial_guarantee_belongs_to_its_offer_and_waits_a_decision_when_it_stops_competing()
    {
        var project = await _w.Open();
        var form = TenderForm(project.Id);
        form.InitialGuaranteeAmount = 300;
        var tender = await _w.Announce(form);
        var bid = await _w.AddBid(tender.Id, "النور");
        var guarantee = await _w.InitialGuarantee(bid.Id, 300);
        Assert.Equal((bid.Id, null, tender.Id, "النور"), (guarantee.BidId, guarantee.ContractId, guarantee.TenderId, guarantee.ContractorName));
        Assert.Equal((300m, 1), ((await _w.Bid(bid.Id)).GuaranteeHeld, (await _w.Bid(bid.Id)).GuaranteesCount));
        var final = new SupervisionGuaranteeFormDto { BidId = bid.Id, Kind = (int)SupervisionGuaranteeKind.Final, Form = (int)SupervisionGuaranteeForm.Cash, Amount = 1, Currency = 1, IssueDate = Day(-1) };
        await Assert.ThrowsAnyAsync<Exception>(() => _w.As(Head, new Application.Features.EngineeringSupervision.Guarantees.Commands.Create.CreateSupervisionGuaranteeCommand(final)));

        _w.AddUser(23, Branch, "أمين الكفالات", SupervisionPermissions.DecideGuarantee);
        await _w.As(Head, new Application.Features.EngineeringSupervision.Tenders.Commands.Fail.FailSupervisionTenderCommand(tender.Id, new SupervisionTenderCloseDto { Reason = "لا تنافس" }));
        Assert.Contains(_w.NotesOf(23), n => n.Title == "تأمينات عروض تنتظر الإفراج");
        Assert.Equal("لا تنافس", (await _w.Tender(tender.Id)).ClosingReason);

        // مرفقات العرض بصلاحية استلامه، وتُعرض لمن يعرض عمليات التعاقد
        var file = await _w.Attach(SupervisionEntityType.Bid, bid.Id);
        Assert.Equal(((int)SupervisionEntityType.Bid, bid.Id, 1), (file.OwnerType, file.OwnerId, (await _w.Bid(bid.Id)).AttachmentsCount));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Attach(SupervisionEntityType.Bid, bid.Id, user: Follower));
    }
}
