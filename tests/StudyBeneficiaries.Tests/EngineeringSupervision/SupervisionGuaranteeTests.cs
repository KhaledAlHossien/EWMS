using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts.Commands.Cancel;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Create;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Decide;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Delete;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Update;
using Application.Features.EngineeringSupervision.Guarantees.Queries.GetAll;
using Application.Features.EngineeringSupervision.Guarantees.Queries.GetById;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Domain.Entities.Notifications;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>التأمينات: إضافتها وتمديدها والإفراج عنها، وتنبيها انتهائها، وتنبيه المشروع المنقطع تحديثه</summary>
public sealed class SupervisionGuaranteeTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private Task<SupervisionGuaranteeDto> Get(int id, int user = Head) => _w.As(user, new GetSupervisionGuaranteeByIdQuery(id));

    private Task<SupervisionGuaranteeDto> Decide(int id, SupervisionGuaranteeStatus status, string? reason = null, DateTime? date = null) =>
        _w.As(Head, new DecideSupervisionGuaranteeCommand(id, new SupervisionGuaranteeDecisionFormDto { Status = (int)status, Reason = reason, Date = date }));

    private Task<int> Alerts(DateTime now) => _w.Background((SupervisionAlerts alerts) => alerts.RunAsync(now));

    [Fact]
    public async Task The_form_depends_on_the_kind_of_guarantee()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        async Task<string> Refused(Action<SupervisionGuaranteeFormDto> change)
        {
            var form = GuaranteeForm(contract.Id);
            change(form);
            return string.Join(" | ", (await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new CreateSupervisionGuaranteeCommand(form)))).Errors.Select(e => e.ErrorMessage));
        }

        Assert.Contains("اسم المصرف مطلوب", await Refused(f => f.BankName = " "));
        Assert.Contains("مبلغ التأمين رقم موجب", await Refused(f => f.Amount = 0));
        Assert.Contains("الإعفاء بلا مبلغ", await Refused(f => f.Form = 4));
        Assert.Contains("لا يكون في المستقبل", await Refused(f => f.IssueDate = DateTime.Today.AddDays(1)));
        Assert.Contains("لا يسبق تاريخ إصداره", await Refused(f => f.ExpiryDate = f.IssueDate.AddDays(-1)));

        // نقدي بلا مصرف، وإعفاء يُسقط المطلوب
        var cash = GuaranteeForm(contract.Id, 100);
        (cash.Form, cash.BankName, cash.Number) = (3, null, null);
        Assert.Equal(("نقدي", "محجوز"), ((await _w.As(Head, new CreateSupervisionGuaranteeCommand(cash))).FormName, "محجوز"));
        await _w.Sign(contract.Id);
        var exemption = GuaranteeForm(contract.Id, 0);
        (exemption.Form, exemption.BankName) = (4, null);
        await _w.As(Head, new CreateSupervisionGuaranteeCommand(exemption));
        var seen = await _w.As(Head, new Application.Features.EngineeringSupervision.Contracts.Queries.GetById.GetSupervisionContractByIdQuery(contract.Id));
        Assert.Equal((true, 0m, 100m, 2), (seen.FinalGuaranteeExempt, seen.FinalGuaranteeRequired, seen.FinalGuaranteeHeld, seen.GuaranteesCount));
        Assert.DoesNotContain(seen.Warnings, w => w.Contains("التأمين النهائي"));
    }

    [Fact]
    public async Task A_decision_is_dated_and_can_be_undone_with_a_reason()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        var guarantee = await _w.AddGuarantee(contract.Id);
        Assert.Equal([2, 3], guarantee.AllowedStatuses);

        await Assert.ThrowsAsync<ValidationException>(() => Decide(guarantee.Id, SupervisionGuaranteeStatus.Forfeited, null, DateTime.Today));   // السبب
        await Assert.ThrowsAsync<ValidationException>(() => Decide(guarantee.Id, SupervisionGuaranteeStatus.Released));                         // التاريخ
        await Assert.ThrowsAsync<ValidationException>(() => Decide(guarantee.Id, SupervisionGuaranteeStatus.Released, null, DateTime.Today.AddDays(1)));
        Assert.Contains("لا يسبق تاريخ إصدار التأمين", (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Decide(guarantee.Id, SupervisionGuaranteeStatus.Released, null, DateTime.Today.AddDays(-6)))).Message);

        var released = await Decide(guarantee.Id, SupervisionGuaranteeStatus.Released, null, DateTime.Today);
        Assert.Equal(("مفرج عنه", "رئيس الإشراف", (DateTime?)DateTime.Today), (released.StatusName, released.DecidedByName, released.DecisionDate));
        Assert.False(released.CanEdit || released.CanDelete);
        Assert.True(released.CanAttach);   // صورة كتاب الإفراج تُرفع بعد القرار
        Assert.Equal([1], released.AllowedStatuses);
        Assert.Contains("تراجع عن القرار أولاً", (await Assert.ThrowsAsync<InvalidOperationException>(() => Decide(guarantee.Id, SupervisionGuaranteeStatus.Forfeited, "س", DateTime.Today))).Message);
        Assert.Contains("تراجع عن القرار أولاً", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new UpdateSupervisionGuaranteeCommand(guarantee.Id, GuaranteeForm(contract.Id))))).Message);

        await Assert.ThrowsAsync<ValidationException>(() => Decide(guarantee.Id, SupervisionGuaranteeStatus.Held));
        var held = await Decide(guarantee.Id, SupervisionGuaranteeStatus.Held, "أُفرج عن كفالة أخرى");
        Assert.Equal((1, null, null, true), (held.Status, held.DecisionDate, held.DecidedByName, held.CanEdit));
        var log = _w.LogOf(SupervisionEntityType.Guarantee, guarantee.Id).Last();
        Assert.Equal(SupervisionLogAction.GuaranteeDecided, log.Action);
        Assert.Contains($"كان: مفرج عنه في {DateTime.Today:yyyy/MM/dd}", log.Details);
    }

    [Fact]
    public async Task A_guarantee_outlives_its_contract_and_a_cancelled_project_but_not_a_completed_one()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        var guarantee = await _w.AddGuarantee(contract.Id, expiry: DateTime.Today.AddDays(60));
        await _w.As(Head, new CancelSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "س" }));
        Assert.Contains("لا يُضاف إليه تأمين", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.AddGuarantee(contract.Id))).Message);

        // يُمدَّد بعد انتهاء العقد حتى يُعاد
        var form = GuaranteeForm(contract.Id, expiry: DateTime.Today.AddDays(90));
        Assert.Equal(90, (await _w.As(Head, new UpdateSupervisionGuaranteeCommand(guarantee.Id, form))).DaysToExpiry);

        // المشروع الملغى: يُقرَّر أمر الكفالة ولا تُعدَّل
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = 4, Reason = "س" }));
        var cancelled = await Get(guarantee.Id);
        Assert.False(cancelled.CanEdit || cancelled.CanDelete || cancelled.CanAttach);
        Assert.Equal([2, 3], cancelled.AllowedStatuses);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new UpdateSupervisionGuaranteeCommand(guarantee.Id, form)));
        await Decide(guarantee.Id, SupervisionGuaranteeStatus.Forfeited, "لم يباشر", DateTime.Today);

        // المكتمل لا كفالة محجوزة فيه، فلا تراجع حتى يُعاد إلى جارٍ
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = 1, Reason = "س" }));
        await _w.AddFinished(project.Id);
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = 3 }));
        Assert.Empty((await Get(guarantee.Id)).AllowedStatuses);
        Assert.Contains("المشروع مكتمل", (await Assert.ThrowsAsync<InvalidOperationException>(() => Decide(guarantee.Id, SupervisionGuaranteeStatus.Held, "س"))).Message);
    }

    [Fact]
    public async Task Filters_find_what_expires_soon()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        var late = await _w.AddGuarantee(contract.Id, expiry: DateTime.Today.AddDays(50));
        var soon = await _w.AddGuarantee(contract.Id, expiry: DateTime.Today.AddDays(20));
        await _w.AddGuarantee(contract.Id);
        async Task<List<int>> Find(SupervisionGuaranteeFilterDto filter, int user = Head) => (await _w.As(user, new GetSupervisionGuaranteesQuery(filter))).Items.Select(g => g.Id).ToList();

        Assert.Equal([soon.Id], await Find(new() { ExpiringWithinDays = 30 }));
        Assert.Equal([soon.Id, late.Id], await Find(new() { ExpiringWithinDays = 60 }));
        Assert.Equal(3, (await Find(new() { ProjectId = project.Id, Status = 1, Search = "التجاري" })).Count);
        Assert.Empty(await Find(new(), Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(soon.Id, Stranger));
        Assert.Equal((true, 20), ((await Get(soon.Id)).ExpiringSoon, (await Get(soon.Id)).DaysToExpiry));
        Assert.False((await Get(late.Id)).ExpiringSoon);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new DeleteSupervisionGuaranteeCommand(soon.Id)));
        await _w.As(Head, new DeleteSupervisionGuaranteeCommand(soon.Id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Get(soon.Id));
    }

    [Fact]
    public async Task Search_finds_contract_and_bid_guarantees_once_each_and_newest_first()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        var final = await _w.AddGuarantee(contract.Id);
        var tender = await _w.Announce(SupervisionWorld.TenderForm(project.Id));
        var bid = await _w.AddBid(tender.Id, "شركة النواعير");
        var initial = await _w.InitialGuarantee(bid.Id, 500);
        async Task<(List<int> Ids, int Total)> Find(string text, int page = 1, int size = 20, int user = Head)
        {
            var found = await _w.As(user, new GetSupervisionGuaranteesQuery(new() { Search = text, Page = page, PageSize = size }));
            return (found.Items.Select(g => g.Id).ToList(), found.TotalCount);
        }

        Assert.Equal([initial.Id], (await Find("النواعير")).Ids);
        Assert.Equal([initial.Id], (await Find(tender.Number)).Ids);
        Assert.Equal([final.Id], (await Find(contract.ContractorName)).Ids);
        // كود المشروع يجمع النوعين بلا تكرار، والأحدث أولاً، والعدد للكل لا للصفحة
        var (ids, total) = await Find(project.Code);
        Assert.Equal([initial.Id, final.Id], ids);
        Assert.Equal(2, total);
        (ids, total) = await Find(project.Code, page: 2, size: 1);
        Assert.Equal([final.Id], ids);
        Assert.Equal(2, total);
        Assert.Equal(0, (await Find("لا أحد")).Total);
        Assert.Equal(0, (await Find(project.Code, user: Stranger)).Total);
    }

    [Fact]
    public async Task Two_alerts_before_expiry_once_each_and_again_after_an_extension()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        var expiry = DateTime.Today.AddDays(40);
        var guarantee = await _w.AddGuarantee(contract.Id, expiry: expiry);
        // تنبيهات الكفالة وحدها (يمر وقت طويل فيُنبَّه عن انقطاع المشروع أيضاً)
        List<Notification> Notes() => _w.NotesOf(Follower).Where(n => n.Type == NotificationType.SupervisionGuaranteeExpiring).ToList();
        async Task<int> Sent(DateTime now)
        {
            var before = Notes().Count;
            await Alerts(now);
            return Notes().Count - before;
        }

        Assert.Equal(0, await Sent(expiry.AddDays(-31)));
        Assert.Equal(1, await Sent(expiry.AddDays(-30).AddHours(9)));
        Assert.Equal(0, await Sent(expiry.AddDays(-29)));
        Assert.Equal(1, await Sent(expiry.AddDays(-15)));
        Assert.Equal(0, await Sent(expiry.AddDays(-10)));
        Assert.All(Notes(), n => Assert.Equal(("SupervisionProject", (int?)project.Id), (n.RelatedEntityType, n.RelatedEntityId)));
        Assert.Contains("ينتهي بعد 30 يوماً", Notes()[0].Message);

        // تمديد: التنبيهان من جديد
        await _w.As(Head, new UpdateSupervisionGuaranteeCommand(guarantee.Id, GuaranteeForm(contract.Id, expiry: expiry.AddDays(100))));
        Assert.Equal(0, await Sent(expiry));
        Assert.Equal(1, await Sent(expiry.AddDays(75)));

        // المفرج عنها لا تنبيه لها
        await Decide(guarantee.Id, SupervisionGuaranteeStatus.Released, null, DateTime.Today);
        Assert.Equal(0, await Sent(expiry.AddDays(95)));
    }

    [Fact]
    public async Task An_expired_guarantee_sends_one_alert_to_whoever_can_act()
    {
        // بلا متابع: لمن يعدّل الكفالات في الفرع
        var form = ProjectForm();
        form.FollowerUserId = null;
        var project = await _w.Open(form);
        var contract = await _w.AddContract(project.Id);
        var guarantee = await _w.AddGuarantee(contract.Id, expiry: DateTime.Today.AddDays(-3));
        Assert.Equal(1, await Alerts(DateTime.Now));
        Assert.Equal(0, await Alerts(DateTime.Now));
        Assert.Contains("انتهى منذ 3 أيام", Assert.Single(_w.NotesOf(Head)).Message);
        Assert.Empty(_w.NotesOf(Stranger));

        // متابع عُطّل حسابه: كأنه بلا متابع. ولا أحد يستقبل: لا يُعلَّم مُرسلاً
        _w.Change(db =>
        {
            db.SupervisionProjects.Single().FollowerUserId = Follower;
            db.Users.Single(u => u.Id == Follower).IsActive = false;
            db.Users.Single(u => u.Id == Head).IsActive = false;
            db.SupervisionGuarantees.Single(g => g.Id == guarantee.Id).SecondAlertAt = null;
        });
        Assert.Equal(0, await Alerts(DateTime.Now));
        _w.Change(db => db.Users.Single(u => u.Id == Head).IsActive = true);
        Assert.Equal(1, await Alerts(DateTime.Now));
        Assert.Equal(2, _w.NotesOf(Head).Count);
    }

    [Fact]
    public async Task A_silent_project_is_reported_once_per_silence()
    {
        var project = await _w.Open();
        _w.Change(db => db.Notifications.RemoveRange(db.Notifications));
        var now = DateTime.Now;
        Assert.Equal(0, await Alerts(now.AddDays(29)));
        Assert.Equal(1, await Alerts(now.AddDays(31)));
        Assert.Equal(0, await Alerts(now.AddDays(45)));
        Assert.Contains("لا تحديث عليه منذ 31 يوماً", Assert.Single(_w.NotesOf(Follower)).Message);

        // تحديث جديد ثم انقطاع آخر
        _w.Change(db => db.SupervisionActivityLogs.Single(l => l.EntityId == project.Id).CreatedAt = now.AddDays(50));
        Assert.Equal(0, await Alerts(now.AddDays(60)));
        Assert.Equal(1, await Alerts(now.AddDays(81)));

        // المعلّق لا يُنبَّه عنه
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = 2, Reason = "تمويل" }));
        Assert.Equal(0, await Alerts(now.AddDays(400)));
    }

    [Theory]
    [InlineData(31, null, null, SupervisionGuaranteeAlert.None)]
    [InlineData(30, null, null, SupervisionGuaranteeAlert.First)]
    [InlineData(30, -1, null, SupervisionGuaranteeAlert.None)]
    [InlineData(15, null, null, SupervisionGuaranteeAlert.Second)]
    [InlineData(0, -20, null, SupervisionGuaranteeAlert.Second)]
    [InlineData(-5, null, null, SupervisionGuaranteeAlert.Second)]
    [InlineData(-5, -30, -10, SupervisionGuaranteeAlert.None)]
    public void Which_alert_is_due(int daysLeft, int? firstSent, int? secondSent, SupervisionGuaranteeAlert expected)
    {
        var today = new DateTime(2026, 6, 1);
        Assert.Equal(expected, SupervisionRules.DueAlert(today.AddDays(daysLeft), today, 30, 15,
            firstSent is int f ? today.AddDays(f) : null, secondSent is int s ? today.AddDays(s) : null));
    }
}
