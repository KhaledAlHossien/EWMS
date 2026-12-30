using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts.Commands.Cancel;
using Application.Features.EngineeringSupervision.Contracts.Commands.Delete;
using Application.Features.EngineeringSupervision.Contracts.Commands.ReturnToPreparation;
using Application.Features.EngineeringSupervision.Contracts.Commands.SaveChecklist;
using Application.Features.EngineeringSupervision.Contracts.Queries.GetChecklist;
using Application.Features.EngineeringSupervision.TenderAwards.Commands.Delete;
using Application.Features.EngineeringSupervision.TenderAwards.Commands.Update;
using Application.Features.EngineeringSupervision.TenderAwards.Queries.GetAll;
using Application.Features.EngineeringSupervision.TenderAwards.Queries.GetById;
using Application.Features.EngineeringSupervision.Tenders.Commands.Cancel;
using Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract;
using Application.Features.EngineeringSupervision.Tenders.Commands.WinnerWithdrew;
using Application.Features.EngineeringSupervision.TenderSessions.Commands.Update;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Path = Domain.Enums.EngineeringSupervision.SupervisionTenderPath;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>كتاب الترسية وإخطار الفائز، والعقد الذي يُنشأ منهما وبطاقته قبل التوقيع، وانسحاب الفائز، والتراجع عن كل ذلك من آخره</summary>
public sealed class SupervisionTenderAwardTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static async Task<string> Refused(Func<Task> run) => (await Assert.ThrowsAsync<InvalidOperationException>(run)).Message;

    private Task<SupervisionContractDto> CreateContract(int tenderId) => _w.As(Head, new CreateSupervisionTenderContractCommand(tenderId, new SupervisionTenderContractFormDto()));

    [Fact]
    public async Task An_award_follows_the_minutes_or_explains_another_choice()
    {
        await _w.AddOpeningCommittees();
        var (tender, cheap, dear) = await _w.Priced(TenderForm((await _w.Open()).Id));
        Assert.Contains("محضر الجلسة المالية", await Refused(() => _w.AddAward(AwardForm(tender.Id))));
        await _w.HoldSession(tender.Id, cheap.Id);
        Assert.True((await _w.Tender(tender.Id)).CanAddAward);

        Assert.Contains("غير ما أوصى به المحضر", await Refused(() => _w.AddAward(AwardForm(tender.Id, dear.Id))));
        Assert.Contains("الاحتياط عرض غير الفائز", await Refused(() => _w.AddAward(AwardForm(tender.Id, cheap.Id, cheap.Id))));
        var form = AwardForm(tender.Id);
        form.Value = 9_001;
        Assert.Contains("أكبر من سعر العرض (9,000)", await Refused(() => _w.AddAward(form)));
        form.DocumentDate = Day(-10);
        Assert.Contains("قبل الجلسة المالية", await Refused(() => _w.AddAward(form)));

        var other = await _w.AddAward(AwardForm(tender.Id, dear.Id, summary: "الأقل سعراً بلا كادر"));
        Assert.Equal((false, 9_500m, 50), (other.IsRecommended, other.Value, other.DurationDays));
        Assert.Contains("الفائز غير ما أوصى به محضر الجلسة المالية", other.Document.Warnings);
        Assert.Contains("كتاب", await Refused(() => _w.AddAward(AwardForm(tender.Id))));   // كتاب واحد في كل مرة
        await _w.As(Head, new DeleteSupervisionTenderAwardCommand(other.Document.Id));

        (form.DocumentDate, form.Value, form.ReserveBidId, form.DurationDays) = (Day(-1), 8_800, dear.Id, 45);
        var award = await _w.AddAward(form);
        Assert.Equal((cheap.Id, true, 8_800m, 9_000m, 45, "شركة الأمل"), (award.BidId, award.IsRecommended, award.Value, award.OfferPrice, award.DurationDays, award.ReserveName));
        Assert.Equal(2, award.Document.Members.Count);   // لجنة الجلسة المالية
        form.Value = 8_700;
        award = await _w.As(Head, new UpdateSupervisionTenderAwardCommand(award.Document.Id, form));
        await _w.Approve(award.Document.Id);

        var awarded = await _w.Tender(tender.Id);
        Assert.Equal(("مرساة بانتظار العقد", "شركة النور", 8_700m, true, true), (awarded.StatusName, awarded.WinnerName, awarded.AwardedValue, awarded.CanCreateContract, awarded.CanAddNotice));
        Assert.Contains("لم يُؤرشف إخطار الفائز بالترسية ومهلته", awarded.Warnings);
        Assert.Equal(("مرسى عليه", "احتياط"), ((await _w.Bid(cheap.Id)).StatusName, (await _w.Bid(dear.Id)).StatusName));
        Assert.Contains(_w.NotesOf(Follower), n => n.Title == "أُرسيت عملية تعاقد" && n.Type == NotificationType.SupervisionTenderStep);
        Assert.Equal(1, (await _w.As(Head, new GetSupervisionTenderAwardsQuery(new SupervisionDocumentFilterDto { TenderId = tender.Id }))).TotalCount);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionTenderAwardByIdQuery(award.Document.Id)));

        // التراجع من آخره: المحضر بعد كتابه
        var minutes = awarded.Papers.Single(p => p.Phase == 3).DocumentId;
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.ToDraft(minutes));
        await _w.ToDraft(award.Document.Id);
        Assert.Equal(("فتح المالي والتنسيب", "مؤهل", "مؤهل"), ((await _w.Tender(tender.Id)).StatusName, (await _w.Bid(cheap.Id)).StatusName, (await _w.Bid(dear.Id)).StatusName));
        // كتاب مسودة لا يمنع تصحيح المحضر، ولا يُرسل حتى يطابقه من جديد
        await _w.ToDraft(minutes);
        Assert.Contains("محضر الجلسة المالية لم يُعتمد", await Refused(() => _w.Submit(award.Document.Id)));
        await _w.Price(cheap.Id, 8_000);
        await _w.As(Head, new UpdateSupervisionTenderSessionCommand(minutes, SessionForm(tender.Id, dear.Id, "الأقل سعراً بلا كادر")));
        await _w.Approve(minutes);
        Assert.Contains("قيمة الترسية أكبر من سعر العرض (8,000)", await Refused(() => _w.Submit(award.Document.Id)));
        (form.Value, form.Summary) = (8_000, "تفاوضنا معه على الكادر");
        await _w.As(Head, new UpdateSupervisionTenderAwardCommand(award.Document.Id, form));
        await _w.Approve(award.Document.Id);
        Assert.Equal(8_000m, (await _w.Tender(tender.Id)).AwardedValue);
    }

    [Fact]
    public async Task The_winner_is_notified_with_a_deadline_then_the_contract_is_built_from_the_award()
    {
        await _w.AddOpeningCommittees();
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1.1", 10, 5), ("1.2", 20, 7));
        var form = TenderForm(project.Id);
        form.Items = boq.Items.Select(i => new SupervisionTenderItemFormDto { BoqItemId = i.Id, Quantity = 8 }).ToList();
        (form.InitialGuaranteeAmount, form.PaymentTerms) = (0, "دفعة أولى 20%");
        var (tender, winner, _) = await _w.Awarded(form);

        Assert.Contains("حدّد مهلة الفائز", await Refused(() => _w.AddDocument(new SupervisionDocumentFormDto
            { Kind = (int)SupervisionDocumentKind.AwardNotice, TenderId = tender.Id, Source = 1, DocumentDate = Day(-1) })));
        var notice = await _w.Notice(tender.Id);
        var notified = await _w.Tender(tender.Id);
        Assert.Equal((Day(10), false, 0), (notified.AwardDeadline, notified.CanAddNotice, notified.Warnings.Count));
        Assert.Contains("أُخطر الفائز", await Refused(() => _w.Notice(tender.Id)));
        await _w.ToDraft(notice.Id);
        Assert.Null((await _w.Tender(tender.Id)).AwardDeadline);
        Assert.Contains($"إخطار بالترسية لم يُؤرشف: {notice.Number}", await Refused(() => _w.Notice(tender.Id)));
        await _w.Approve(notice.Id);
    }

    [Fact]
    public async Task A_contract_carries_the_offer_and_the_tender_follows_it()
    {
        await _w.AddOpeningCommittees();
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1.1", 10, 5), ("1.2", 20, 7));
        var form = TenderForm(project.Id);
        form.Items = boq.Items.Select(i => new SupervisionTenderItemFormDto { BoqItemId = i.Id, Quantity = 8 }).ToList();
        form.PaymentTerms = "دفعة أولى 20%";
        var (tender, winner, reserve) = await _w.Awarded(form);
        var contract = await CreateContract(tender.Id);
        Assert.Equal((tender.Id, tender.Number, "شركة النور", 9_000m, 50, "دفعة أولى 20%"),
            (contract.TenderId, contract.TenderNumber, contract.ContractorName, contract.Value, contract.DurationDays, contract.PaymentTerms));
        Assert.Equal([("1.1", 8m, 0m), ("1.2", 8m, 0m)], contract.Items.Select(i => (i.Code, i.Quantity, i.UnitPrice)));   // عُرض بسعر إجمالي
        Assert.Contains("عقد", await Refused(() => CreateContract(tender.Id)));
        var bound = await _w.Tender(tender.Id);
        Assert.Equal((contract.Id, false, false, false), (bound.ContractId, bound.CanCreateContract, bound.CanCancel, bound.CanRecordWinnerWithdrawal));
        Assert.Contains("عقد", await Refused(() => _w.As(Head, new CancelSupervisionTenderCommand(tender.Id, new SupervisionTenderCloseDto { Reason = "سبب" }))));
        var award = bound.Papers.Single(p => p.Kind == (int)SupervisionDocumentKind.TenderAward).DocumentId;
        Assert.Contains("أُنشئ من الترسية عقد", await Refused(() => _w.ToDraft(award)));

        // بطاقة التحقق قبل التوقيع
        var card = await _w.As(Head, new GetSupervisionContractChecklistQuery(contract.Id));
        Assert.Equal((10, 10, true), (card.Items.Count, card.Missing, card.CanEdit));
        card = await _w.As(Head, new SaveSupervisionContractChecklistCommand(contract.Id, new SupervisionContractChecklistDto
        {
            Answers = card.Items.Skip(1).Select(i => new SupervisionChecklistAnswerFormDto { ItemId = i.ItemId, IsAvailable = true }).ToList()
        }));
        Assert.Equal(1, card.Missing);

        // بنود بلا أسعار: تنبيه قيد الإعداد، ومنع عند التوقيع
        const string unpriced = "بنود بلا سعر: 2 — اكتب أسعارها قبل التوقيع، أو احذفها إن كان العقد بقيمة إجمالية";
        Assert.Contains(unpriced, contract.Warnings);
        Assert.Equal(unpriced, await Refused(() => _w.Sign(contract.Id)));
        contract = await _w.PriceItems(contract.Id, 500);
        Assert.DoesNotContain(contract.Warnings, x => x.Contains("بلا سعر"));
        await _w.Sign(contract.Id);
        Assert.Equal(("وُقّع عقدها", 0), ((await _w.Tender(tender.Id)).StatusName, (await _w.Tender(tender.Id)).Warnings.Count));
        Assert.Contains("الإعداد", await Refused(() => _w.As(Head, new SaveSupervisionContractChecklistCommand(contract.Id, new SupervisionContractChecklistDto()))));
        await _w.As(Head, new ReturnSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "خطأ في الرقم" }));
        Assert.Equal("مرساة بانتظار العقد", (await _w.Tender(tender.Id)).StatusName);
        await _w.Sign(contract.Id);
        await _w.As(Head, new CancelSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "امتنع المقاول" }));
        var free = await _w.Tender(tender.Id);
        Assert.Equal(("مرساة بانتظار العقد", null, true), (free.StatusName, free.ContractId, free.CanRecordWinnerWithdrawal));

        // انسحب الفائز: تُرسى على الاحتياط بكتاب جديد، وتبقى الوثائق القديمة سجلاً
        var after = await _w.As(Head, new RecordSupervisionTenderWinnerWithdrawalCommand(tender.Id, new SupervisionReasonDto { Reason = "امتنع عن التوقيع" }));
        Assert.Equal(("فتح المالي والتنسيب", 1, (string?)null), (after.StatusName, after.ValidBidsCount, after.WinnerName));
        Assert.Equal(("منسحب", "امتنع عن التوقيع", false), ((await _w.Bid(winner.Id)).StatusName, (await _w.Bid(winner.Id)).ExclusionReason, (await _w.Bid(winner.Id)).CanUndoWithdraw));
        Assert.Contains("انسحب الفائز بهذه الترسية", await Refused(() => _w.ToDraft(award)));
        await _w.Approve((await _w.AddAward(AwardForm(tender.Id, reserve.Id, summary: "الاحتياط بعد انسحاب الفائز"))).Document.Id);
        Assert.Equal("شركة الأمل", (await _w.Tender(tender.Id)).WinnerName);
        var second = await CreateContract(tender.Id);
        Assert.Equal((9_500m, "شركة الأمل"), (second.Value, second.ContractorName));
        await _w.As(Head, new DeleteSupervisionContractCommand(second.Id));
        Assert.True((await _w.Tender(tender.Id)).CanCreateContract);
    }

    [Fact]
    public async Task Offer_prices_reach_the_contract_and_idle_guarantees_wait_a_decision()
    {
        await _w.AddOpeningCommittees();
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1.1", 10, 5), ("1.2", 20, 7));
        var form = TenderForm(project.Id, Path.Direct);
        form.Items = [new() { BoqItemId = boq.Items[0].Id, Quantity = 10 }, new() { BoqItemId = boq.Items[1].Id, Quantity = 20 }];
        var tender = await _w.Announce(form);
        var (first, second) = (await _w.AddBid(tender.Id, "النور"), await _w.AddBid(tender.Id, "الأمل"));
        await _w.InitialGuarantee(first.Id, 50);
        await _w.InitialGuarantee(second.Id, 50);
        await _w.StartOpening(tender.Id);
        await _w.As(Head, new Application.Features.EngineeringSupervision.Bids.Commands.EnterPrice.EnterSupervisionBidPriceCommand(first.Id, new SupervisionBidPriceFormDto
        {
            DurationDays = 30, Items = [new() { BoqItemId = boq.Items[0].Id, UnitPrice = 5 }, new() { BoqItemId = boq.Items[1].Id, UnitPrice = 10 }]
        }));
        await _w.Price(second.Id, 400);
        await _w.HoldSession(tender.Id, first.Id);
        _w.AddUser(27, Branch, "أمين الكفالات", SupervisionPermissions.DecideGuarantee, SupervisionPermissions.ViewGuarantees);
        Task<int> Idle() => _w.Background<ISupervisionTenderService, int>(s => s.CountIdleGuaranteesAsync(tender.Id));
        Assert.Equal(0, await Idle());
        await _w.Approve((await _w.AddAward(AwardForm(tender.Id))).Document.Id);
        Assert.Equal(1, await Idle());   // تأمين غير الفائز وحده
        Assert.Contains(_w.NotesOf(27), n => n.Title == "تأمينات عروض تنتظر الإفراج");

        var contract = await CreateContract(tender.Id);
        Assert.Equal(250m, contract.Value);
        Assert.Equal([5m, 10m], contract.Items.Select(i => i.UnitPrice));
        await _w.Sign(contract.Id);
        Assert.Equal(2, await Idle());   // وُقّع العقد: تأمين الفائز أيضاً
    }

    [Fact]
    public async Task The_winner_deadline_is_alerted_once_until_the_contract_is_signed()
    {
        await _w.AddOpeningCommittees();
        var (tender, _, _) = await _w.Awarded(TenderForm((await _w.Open()).Id));
        await _w.Notice(tender.Id, Day(5));
        Task<int> Run(DateTime now) => _w.Background<SupervisionAlerts, int>(a => a.RunAsync(now));
        List<string> Alerts(int user) => _w.NotesOf(user).Where(n => n.Type == NotificationType.SupervisionTenderAlert && n.RelatedEntityId == tender.Id).Select(n => n.Title).ToList();
        _w.AddUser(28, Branch, "منشئ العقود", SupervisionPermissions.CreateContract);
        _w.AddUser(29, Branch, "موقّع العقود", SupervisionPermissions.SignContract);
        await Run(Day(1));
        Assert.Empty(Alerts(Follower));
        await Run(Day(2));
        await Run(Day(5).AddHours(10));
        const string soon = "اقترب موعد توقيع عقد ترسية";
        foreach (var user in new[] { Follower, 28, 29 }) Assert.Equal([soon], Alerts(user));   // لا عقد بعد: لمن ينشئه أيضاً
        Assert.Contains("بقي 3 أيام) ولم يُنشأ العقد بعد", _w.NotesOf(29).Last().Message, StringComparison.Ordinal);
        await Run(Day(6));
        await Run(Day(7));
        Assert.Equal([soon, "انتهت مهلة الفائز ولم يُوقَّع العقد"], Alerts(Follower));
        Assert.Equal([soon], Alerts(29));
    }
}
