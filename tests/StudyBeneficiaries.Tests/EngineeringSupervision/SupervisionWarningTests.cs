using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetAll;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetById;
using Application.Features.EngineeringSupervision.Dashboards.Queries.GetContracting;
using Application.Features.EngineeringSupervision.Warnings.Commands.Delete;
using Application.Features.EngineeringSupervision.Warnings.Commands.Update;
using Application.Features.EngineeringSupervision.Warnings.Queries.GetAll;
using Domain.Entities.Notifications;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Reason = Domain.Enums.EngineeringSupervision.SupervisionWarningReason;
using Role = Domain.Enums.EngineeringSupervision.SupervisionSignerRole;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>إنذارات المقاولين: نموذجها وتوقيعها، ومتى تُقترح، وصفحة المقاول، والتنبيه حين تبلغ الغرامة سقفها أو تنتهي المهلة</summary>
public sealed class SupervisionWarningTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionWarningTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    private static async Task Refused<TException>(string message, Func<Task> run) where TException : Exception =>
        Assert.Contains(message, (await Assert.ThrowsAsync<TException>(run)).Message, StringComparison.Ordinal);

    private Task<int> Run(int daysFromToday = 0) => _w.Background((SupervisionAlerts alerts) => alerts.RunAsync(Day(daysFromToday).AddHours(10)));

    private List<Notification> Told(int user) => _w.NotesOf(user).Where(n => n.Type == NotificationType.SupervisionContractorWarning).ToList();

    private Task<SupervisionContractorDto> Contractor(int id, int user = Head) => _w.As(user, new GetSupervisionContractorByIdQuery(id));

    // ════════════════════ الكتاب ════════════════════

    [Fact]
    public async Task A_warning_is_signed_and_counts_down_its_deadline()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        Assert.True(contract.CanAddWarning);
        var warning = await _w.AddWarning(WarningForm(contract.Id, Reason.Specifications));
        Assert.Equal((SupervisionRules.Name(Reason.Specifications), Day(10), null), (warning.ReasonName, warning.Deadline, warning.DaysLeft));
        Assert.StartsWith("CW-", warning.Document.Number, StringComparison.Ordinal);
        var sent = await _w.Submit(warning.Document.Id);
        Assert.Equal([(int)Role.Contracts, (int)Role.BranchHead], sent.Signatures.Select(s => s.Role!.Value));
        Assert.False(sent.NeedsScan);
        await _w.SignAll(warning.Document.Id);
        warning = await _w.WarningOf(warning.Document.Id);
        Assert.Equal(((int)SupervisionDocumentStatus.Archived, 10, 1), (warning.Document.Status, warning.DaysLeft, warning.Sequence));
        Assert.Contains(_w.NotesOf(Follower), n => n.Title == "وُجّه إنذار إلى مقاول" && n.Message.Contains($"{Day(10):yyyy/MM/dd}", StringComparison.Ordinal));

        // إنذار ثانٍ بالمخالفة نفسها مسموح ويُنبَّه إليه
        var second = await _w.AddWarning(WarningForm(contract.Id, Reason.Specifications));
        Assert.Contains(second.Document.Warnings, m => m.Contains($"لم تنتهِ مهلته: {warning.Document.Number}", StringComparison.Ordinal));
        _w.PassDeadline(warning.Document.Id, 1);
        Assert.Empty((await _w.WarningOf(second.Document.Id)).Document.Warnings);
        Assert.Contains((await _w.WarningOf(warning.Document.Id)).Document.Warnings, m => m.StartsWith("انتهت مهلة الإنذار", StringComparison.Ordinal));
        Assert.Equal(2, (await _w.As(Head, new GetSupervisionWarningsQuery(new SupervisionDocumentFilterDto { ContractId = contract.Id }))).TotalCount);
        Assert.Equal(0, (await _w.As(Stranger, new GetSupervisionWarningsQuery(new SupervisionDocumentFilterDto()))).TotalCount);
    }

    [Fact]
    public async Task The_form_and_the_stage_are_checked()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        async Task Invalid(string message, Action<SupervisionWarningFormDto> with)
        {
            var form = WarningForm(contract.Id);
            with(form);
            Assert.Contains(message, string.Join('|', (await Assert.ThrowsAsync<ValidationException>(() => _w.AddWarning(form))).Errors.Select(e => e.ErrorMessage)), StringComparison.Ordinal);
        }
        await Invalid("اختر المخالفة", f => f.Reason = 5);
        await Invalid("المطلوب من المقاول مطلوب", f => f.RequiredAction = " ");
        await Invalid("مهلة الإنذار مطلوبة", f => f.Deadline = default);
        await Invalid("لا تسبق تاريخ كتابه", f => f.Deadline = Day(-1));
        await Invalid("أبعد من سنتين", f => f.Deadline = Day(800));

        var preparing = await _w.AddContract(project.Id);
        Assert.False(preparing.CanAddWarning);
        await Refused<InvalidOperationException>("الإنذار لمقاول عقد موقّع", () => _w.AddWarning(WarningForm(preparing.Id)));
        await _w.Sign(preparing.Id);
        Assert.True((await _w.Contract(preparing.Id)).CanAddWarning);   // تأخره عن المباشرة يُنذر به أيضاً
        var finished = await _w.AddFinished(project.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.AddWarning(WarningForm(finished.Id)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.AddWarning(WarningForm(contract.Id), Stranger));
    }

    [Fact]
    public async Task A_deadline_that_passed_in_the_draft_is_renewed_before_sending()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        var warning = (await _w.AddWarning(WarningForm(contract.Id))).Document.Id;
        _w.PassDeadline(warning, 2);
        await Refused<InvalidOperationException>("مهلة الإنذار انتهت", () => _w.Submit(warning));
        var edited = await _w.As(Head, new UpdateSupervisionWarningCommand(warning, WarningForm(contract.Id, Reason.Documents, 5)));
        Assert.Equal((SupervisionRules.Name(Reason.Documents), Day(5)), (edited.ReasonName, edited.Deadline));
        Assert.Contains(_w.LogOf(SupervisionEntityType.Document, warning), l => l.Action == SupervisionLogAction.Edited && l.Details!.Contains("المهلة", StringComparison.Ordinal));
        await _w.Approve(warning);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionWarningCommand(warning)));
        await _w.ToDraft(warning);
        await _w.As(Head, new DeleteSupervisionWarningCommand(warning));
        Assert.Equal(0, _w.Read(db => db.SupervisionWarnings.Count()));
    }

    // ════════════════════ الاقتراح ════════════════════

    [Fact]
    public async Task A_warning_is_suggested_when_the_penalty_reaches_its_cap()
    {
        var project = await _w.Open();
        var late = await _w.AddRunning(project.Id, 95);   // تأخر خمسة أيام: لم يبلغ السقف
        Assert.Empty(late.SuggestedWarnings);
        var capped = await _w.AddRunning(project.Id, 400);
        var suggestion = Assert.Single(capped.SuggestedWarnings);
        Assert.Equal((int)Reason.ExecutionDelay, suggestion.Reason);
        Assert.Contains("بلغت غرامة التأخير سقفها", suggestion.Why, StringComparison.Ordinal);

        // إنذار يُعدّ أو في مهلته يُخفي الاقتراح، وانتهاء المهلة يعيده مع ذكره
        var warning = (await _w.AddWarning(WarningForm(capped.Id))).Document;
        Assert.Empty((await _w.Contract(capped.Id)).SuggestedWarnings);
        await _w.Approve(warning.Id);
        Assert.Empty((await _w.Contract(capped.Id)).SuggestedWarnings);
        _w.PassDeadline(warning.Id, 1);
        Assert.Contains($"وانتهت مهلة الإنذار {warning.Number}", Assert.Single((await _w.Contract(capped.Id)).SuggestedWarnings).Why, StringComparison.Ordinal);
        // وتمديد المدة بأمر يزيل سببه
        var form = ChangeForm(capped.Id);
        form.ExtensionDays = 400;
        await _w.Changed(form);
        Assert.Empty((await _w.Contract(capped.Id)).SuggestedWarnings);
    }

    [Fact]
    public async Task A_warning_is_suggested_for_a_guarantee_that_was_not_extended()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        await _w.AddGuarantee(contract.Id, 500, Day(-1));
        await _w.AddGuarantee(contract.Id, 500, Day(1));
        var suggestion = Assert.Single((await _w.Contract(contract.Id)).SuggestedWarnings);
        Assert.Equal((int)Reason.GuaranteeExtension, suggestion.Reason);
        // لمن لا يملك إضافته: لا اقتراح
        Assert.Empty((await _w.Contract(contract.Id, Follower)).SuggestedWarnings);
    }

    // ════════════════════ صفحة المقاول ════════════════════

    [Fact]
    public async Task The_contractor_page_counts_approved_warnings_of_every_branch()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        await _w.AddWarning(WarningForm(contract.Id));
        Assert.Null((await Contractor(contract.ContractorId)).WarningLetters);   // المسودة لم توجَّه إليه
        await _w.Warned(WarningForm(contract.Id));
        await _w.Warned(WarningForm(contract.Id));
        await _w.Warned(WarningForm(contract.Id, Reason.Documents));
        var letters = (await Contractor(contract.ContractorId)).WarningLetters!;
        Assert.Equal((3, SupervisionRules.Name(Reason.Documents)), (letters.Count, letters.LastReasonName));
        Assert.Equal([((int)Reason.ExecutionDelay, 2), ((int)Reason.Documents, 1)], letters.Reasons.Select(r => (r.Reason, r.Count)));
        // سجل المقاولين مشترك: يراها الفرع الآخر، ولا يراها من لا يملك عرض الإنذارات
        _w.AddUser(90, OtherBranch, "فرع آخر", SupervisionPermissions.ViewContractors, SupervisionPermissions.ViewWarnings);
        _w.AddUser(91, Branch, "بلا إنذارات", SupervisionPermissions.ViewContractors);
        Assert.Equal(3, (await Contractor(contract.ContractorId, 90)).WarningLetters!.Count);
        Assert.Null((await Contractor(contract.ContractorId, 91)).WarningLetters);
        var list = await _w.As(Head, new GetSupervisionContractorsQuery(new SupervisionContractorFilterDto()));
        Assert.Equal(3, list.Items.Single(c => c.Id == contract.ContractorId).WarningLetters!.Count);
    }

    // ════════════════════ التنبيه واللوحة ════════════════════

    [Fact]
    public async Task The_cap_and_the_end_of_a_deadline_are_told_once()
    {
        const int Writer = 90;
        _w.AddUser(Writer, Branch, "كاتب الإنذارات", SupervisionPermissions.ViewWarnings, SupervisionPermissions.CreateWarning);
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 400);
        await Run();
        await Run();
        // للمتابع ولمن يكتب الإنذارات معاً
        foreach (var user in new[] { Follower, Writer })
            Assert.Equal(("بلغت غرامة التأخير سقفها", SupervisionKit.ContractNotice, contract.Id), Assert.Single(Told(user)) is var n ? (n.Title, n.RelatedEntityType, n.RelatedEntityId) : default);

        var warning = await _w.Warned(WarningForm(contract.Id, deadlineInDays: 3));
        await Run(3);
        Assert.Single(Told(Follower));   // يوم المهلة الأخير له
        await Run(4);
        await Run(5);
        Assert.Equal(("انتهت مهلة إنذار مقاول", SupervisionKit.DocumentNotice, warning.Document.Id), Told(Follower)[1] is var last ? (last.Title, last.RelatedEntityType, last.RelatedEntityId) : default);
        Assert.Equal((2, 1), (Told(Follower).Count, Told(Writer).Count));   // للمشروع متابع
    }

    [Fact]
    public async Task An_extension_brings_the_time_alerts_back_to_their_new_dates()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 80);
        List<string> Titles() => _w.NotesOf(Follower).Where(n => n.Type == NotificationType.SupervisionContractTime).Select(n => n.Title).ToList();
        await Run();
        await Run(11);
        Assert.Equal(["انقضى 75% من مدة عقد", "انتهت مدة عقد وأعماله جارية"], Titles());
        var form = ChangeForm(contract.Id);
        form.ExtensionDays = 90;   // 180 يوماً: مضى منها 80
        await _w.Changed(form);
        await Run();
        await Run(12);   // 92 يوماً من 180
        Assert.Equal(["انقضى 75% من مدة عقد", "انتهت مدة عقد وأعماله جارية", "انقضى 50% من مدة عقد"], Titles());
    }

    [Fact]
    public async Task The_dashboard_shows_deadlines_and_contracts_near_their_limit()
    {
        var project = await _w.Open();
        var near = await _w.AddRunning(project.Id, 30, Item("1", 100, 10));
        var far = await _w.AddRunning(project.Id, 30, Item("1", 100, 10));
        await _w.Changed(ChangeForm(near.Id, Line(near.Items[0].Id, 22)));
        await _w.Changed(ChangeForm(far.Id, Line(far.Items[0].Id, 5)));
        var warning = await _w.Warned(WarningForm(near.Id, deadlineInDays: 6));
        var board = await _w.As(Head, new GetSupervisionContractingDashboardQuery(null, 30));
        Assert.Equal((near.Id, 1, true), Assert.Single(board.ChangeLimits) is var c ? (c.ContractId, board.ChangeLimitsTotal, c.Limit.IsNear) : default);
        Assert.Contains("زيادات أوامر التغيير 22% من قيمة العقد", board.ChangeLimits[0].Notice, StringComparison.Ordinal);
        Assert.Equal((warning.Document.Id, 6), board.Deadlines.Single(d => d.Kind == (int)SupervisionDeadlineKind.WarningEnd) is var d ? (d.EntityId, d.DaysLeft) : default);
        Assert.Contains((await _w.Contract(near.Id)).Warnings, m => m.Contains("اقتربت من حدها (25%)", StringComparison.Ordinal));
        Assert.Equal(0, (await _w.As(Stranger, new GetSupervisionContractingDashboardQuery(null, 30))).ChangeLimitsTotal);
    }
}
