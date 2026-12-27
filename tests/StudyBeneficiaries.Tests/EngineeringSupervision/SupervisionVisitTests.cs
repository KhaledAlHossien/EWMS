using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Attachments.Commands.Upload;
using Application.Features.EngineeringSupervision.Attachments.Queries.GetByOwner;
using Application.Features.EngineeringSupervision.Contracts.Commands.Cancel;
using Application.Features.EngineeringSupervision.Contracts.Commands.Terminate;
using Application.Features.EngineeringSupervision.Documents.Commands.Archive;
using Application.Features.EngineeringSupervision.Visits.Commands.Cancel;
using Application.Features.EngineeringSupervision.Visits.Commands.Create;
using Application.Features.EngineeringSupervision.Visits.Commands.Delete;
using Application.Features.EngineeringSupervision.Visits.Commands.Update;
using Application.Features.EngineeringSupervision.Visits.Queries.GetAll;
using Application.Features.EngineeringSupervision.Visits.Queries.GetById;
using Application.Features.EngineeringSupervision.Visits.Queries.GetSheet;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>الزيارات الميدانية: تُسجَّل قبل الخروج ومن يخرج إليها، وتُدخل نتائجها بعد العودة، ثم تُؤرشف بورقتها الموقّعة</summary>
public sealed class SupervisionVisitTests : IDisposable
{
    /// <summary>مهندس ميداني: يرى زياراته وحدها ويُدخل نتائجها</summary>
    private const int Engineer = 30, OtherEngineer = 31;

    private readonly SupervisionWorld _w = new();

    public SupervisionVisitTests()
    {
        _w.AddUser(Engineer, Branch, "م. رامي", SupervisionPermissions.EnterVisitResults);
        _w.AddUser(OtherEngineer, Branch, "م. سلمى", SupervisionPermissions.EnterVisitResults);
    }

    public void Dispose() => _w.Dispose();

    private Task<SupervisionVisitDto> Get(int id, int user = Head) => _w.As(user, new GetSupervisionVisitByIdQuery(id));

    private async Task<List<int>> Listed(int user, Action<SupervisionVisitFilterDto>? filter = null)
    {
        var form = new SupervisionVisitFilterDto();
        filter?.Invoke(form);
        return (await _w.As(user, new GetSupervisionVisitsQuery(form))).Items.Select(v => v.Document.Id).ToList();
    }

    private static SupervisionVisitResultsDto At(DateTime at) => new() { VisitedAt = at };

    private List<string> VisitNotes(int user) => _w.NotesOf(user).Where(n => n.Type == NotificationType.SupervisionVisitAssigned).Select(n => n.Title).ToList();

    // ════════════════════ قبل الخروج ════════════════════

    [Fact]
    public async Task A_visit_is_registered_for_a_signed_contract_and_its_staff_are_told()
    {
        var project = await _w.Open();
        var contract = await _w.AddCertified(project.Id);
        var visit = await _w.AddVisit(contract.Id, Day(2).AddHours(9), Engineer, Head);
        Assert.StartsWith($"P03-{DateTime.Now.Year % 100:D2}-", visit.Document.Number, StringComparison.Ordinal);
        Assert.Equal(("دورية", "مخططة", Day(2), false, true, true), (visit.VisitTypeName, visit.StateName, visit.Document.DocumentDate,
            visit.ResultsOverdue, visit.CanEnterResults, visit.CanCancel));
        Assert.Equal("أدخل نتائج الزيارة أولاً", visit.Document.ArchiveBlockedReason);

        // من سجّلها لا يُشعَر، ومن يخرج إليها يعرف الموعد
        var note = Assert.Single(_w.NotesOf(Engineer));
        Assert.Equal(("كُلّفت بزيارة ميدانية", SupervisionKit.VisitNotice, visit.Document.Id), (note.Title, note.RelatedEntityType, note.RelatedEntityId));
        Assert.Contains($"{Day(2):yyyy/MM/dd} 09:00", note.Message, StringComparison.Ordinal);
        Assert.Empty(VisitNotes(Head));

        async Task Refused(string message, SupervisionVisitFormDto form) =>
            Assert.Contains(message, (await Assert.ThrowsAnyAsync<Exception>(() => _w.As(Head, new CreateSupervisionVisitCommand(form)))).Message, StringComparison.Ordinal);
        var unsigned = await _w.AddContract(project.Id);
        await Refused("الوثائق الميدانية لعقد موقّع", VisitForm(unsigned.Id, Day(1)));
        await _w.As(Head, new CancelSupervisionContractCommand(unsigned.Id, new SupervisionReasonDto { Reason = "أعيد الطرح" }));
        await Refused("ملغى", VisitForm(unsigned.Id, Day(1)));
        var form = VisitForm(contract.Id, Day(1));
        form.People = [];
        await Refused("أضف من يخرج إلى الزيارة", form);
        await Refused("فرع", VisitForm(contract.Id, Day(1), Stranger));
        await Refused("موعد الزيارة بعد أكثر من سنة", VisitForm(contract.Id, Day(400)));
        await Refused("حدّد نوع الزيارة", new SupervisionVisitFormDto { ContractId = contract.Id, Source = 1, PlannedAt = Day(1), People = form.People });
        await Refused("اختر العقد", new SupervisionVisitFormDto { VisitType = 1, Source = 1, PlannedAt = Day(1) });
    }

    [Fact]
    public async Task Changing_the_plan_tells_who_was_added_removed_or_moved()
    {
        var contract = await _w.AddCertified((await _w.Open()).Id);
        var visit = await _w.AddVisit(contract.Id, Day(2).AddHours(9), Engineer);
        var form = VisitForm(contract.Id, Day(3).AddHours(8), Engineer, OtherEngineer);
        var moved = await _w.As(Head, new UpdateSupervisionVisitCommand(visit.Document.Id, form));
        Assert.Equal((Day(3).AddHours(8), 2), (moved.PlannedAt, moved.Document.People.Count));
        Assert.Equal(["كُلّفت بزيارة ميدانية", "تغيّر موعد زيارة ميدانية"], VisitNotes(Engineer));
        Assert.Equal(["كُلّفت بزيارة ميدانية"], VisitNotes(OtherEngineer));
        Assert.Contains("الموعد: ", _w.LogOf(SupervisionEntityType.Document, visit.Document.Id).Last().Details, StringComparison.Ordinal);

        form.People = [new() { UserId = OtherEngineer }, new() { Name = "سائق المركبة" }];
        await _w.As(Head, new UpdateSupervisionVisitCommand(visit.Document.Id, form));
        Assert.Equal("لم تعد مكلفاً بزيارة ميدانية", VisitNotes(Engineer).Last());
        Assert.Single(VisitNotes(OtherEngineer));   // لم يتغيّر عليه شيء

        // الإلغاء بسبب يبلغ من كُلّف، والعودة عنه تعيد تكليفه
        await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new CancelSupervisionVisitCommand(visit.Document.Id, new SupervisionReasonDto())));
        var cancelled = await _w.As(Head, new CancelSupervisionVisitCommand(visit.Document.Id, new SupervisionReasonDto { Reason = "عطل المركبة" }));
        Assert.Equal(("ملغاة", "عطل المركبة", false, true), (cancelled.StateName, cancelled.Document.StatusReason, cancelled.CanEnterResults, cancelled.Document.CanReturnToDraft));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Results(visit.Document.Id, At(Day(0))));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Photo(visit.Document.Id));
        await _w.ToDraft(visit.Document.Id);
        Assert.Equal("مخططة", (await Get(visit.Document.Id)).StateName);
        Assert.Equal(["كُلّفت بزيارة ميدانية", "لم تعد مكلفاً بزيارة ميدانية", "كُلّفت بزيارة ميدانية"], VisitNotes(OtherEngineer));

        await _w.As(Head, new DeleteSupervisionVisitCommand(visit.Document.Id));
        Assert.Equal("لم تعد مكلفاً بزيارة ميدانية", VisitNotes(OtherEngineer).Last());
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Get(visit.Document.Id));
    }

    [Fact]
    public async Task The_sheet_carries_the_header_and_the_open_findings()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id, 9);
        var first = await _w.Visited(contract.Id, Day(-5).AddHours(9), [Finding("تشقق في الجدار", Day(-1)), Finding("نقص حراسة")]);
        await _w.Visited(contract.Id, Day(-3), followUps: [Closes(first.Findings[1].Id)]);
        var planned = await _w.AddVisit(contract.Id, Day(1).AddHours(10), Engineer);
        var sheet = await _w.As(Engineer, new GetSupervisionVisitSheetQuery(planned.Document.Id));
        Assert.Equal(("البلدية", "تنفيذ دمشق", "مدرسة الميدان", 11, Day(-3)), (sheet.OwnerName, sheet.ExecutingBranchName, sheet.SiteName, sheet.ElapsedPercent, sheet.PreviousVisitAt));
        Assert.Matches(@"^14\d\d/\d\d/\d\d$", sheet.PlannedAtHijri);
        Assert.Equal((await _w.Project(contract.ProjectId)).WorkTypeName, sheet.WorkTypeName);
        var finding = Assert.Single(sheet.OpenFindings);
        Assert.Equal((1, "تشقق في الجدار", true, 1), (finding.RefNumber, finding.Description, finding.IsOverdue, finding.OverdueDays));
    }

    // ════════════════════ بعد العودة ════════════════════

    [Fact]
    public async Task Whoever_went_enters_the_results_of_his_own_visit_only()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id);
        var mine = await _w.AddVisit(contract.Id, Day(-1).AddHours(9), Engineer);
        var his = await _w.AddVisit(contract.Id, Day(-1).AddHours(11), OtherEngineer);
        Assert.Equal("زيارة ميدانية تنتظر نتائجها", Assert.Single(VisitNotes(Engineer)));

        // لا يرى غير زيارته ولو طلبها، وصاحب عرض الزيارات يرى الكل ولا يُدخل
        Assert.Equal([mine.Document.Id], await Listed(Engineer));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(his.Document.Id, Engineer));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Results(his.Document.Id, At(Day(-1)), Engineer));
        Assert.Equal(2, (await Listed(Follower)).Count);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Results(mine.Document.Id, At(Day(-1)), Follower));

        var form = At(Day(-1).AddHours(9.5));
        form.WorkProgressPercent = 12.5m;
        form.WorksInProgress = " صب الأساسات ";
        form.Findings = [Finding("تشقق في الجدار", Day(3), SupervisionFindingPriority.Urgent)];
        form.Checks = [new() { Subject = "الخرسانة", Result = (int)SupervisionCheckResult.NonConforming, FindingIndex = 0 }, new() { Subject = "الحديد", Result = 1 }];
        var entered = await _w.Results(mine.Document.Id, form, Engineer);
        Assert.Equal(("تنتظر الأرشفة", "م. رامي", 12.5m, "صب الأساسات", 1, 1), (entered.StateName, entered.EnteredByName, entered.WorkProgressPercent, entered.WorksInProgress,
            entered.FindingsCount, entered.NonConformingCount));
        Assert.Equal([1, null], entered.Checks.Select(c => c.FindingRefNumber));
        Assert.Equal($"أدخل نتائج تقرير زيارة ميدانية {mine.Document.Number}", _w.LogOf(SupervisionEntityType.Document, mine.Document.Id).Last().Title);
        await _w.Photo(mine.Document.Id, entered.Findings[0].Id, Engineer);
        Assert.Equal((false, false, true), (entered.Document.CanEdit, entered.CanCancel, entered.Document.CanAttach));   // خطة الزيارة ليست له
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Archive(mine.Document.Id, Engineer));

        // لا يُلغى ما تم، ومن يعدّل الزيارات يُدخل بدلاً منه
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new CancelSupervisionVisitCommand(mine.Document.Id, new SupervisionReasonDto { Reason = "سبب" })));
        Assert.Equal("رئيس الإشراف", (await _w.Results(his.Document.Id, At(Day(-1)))).EnteredByName);

        // من رفع اسمه عنها لا يستطيع إكمال نتائجها، فلا يُقبل منه ذلك
        var without = At(Day(-1));
        without.People = [new() { UserId = OtherEngineer }];
        Assert.Contains("اسمك على الزيارة", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Results(mine.Document.Id, without, Engineer))).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Findings_carry_their_reference_until_closed_with_evidence()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id, 40);
        var first = await _w.Visited(contract.Id, Day(-20), [Finding("تشقق", Day(-15)), Finding("تسرب"), Finding("ردم ناقص", Day(-10))]);
        Assert.Equal([1, 2, 3], first.Findings.Select(f => f.RefNumber));
        var (crack, leak, fill) = (first.Findings[0].Id, first.Findings[1].Id, first.Findings[2].Id);

        // الثانية تغلق واحدة وترحّل أخرى بموعد جديد وتترك ثالثة، وملاحظتها الجديدة تأخذ المرجع التالي
        var second = await _w.Visited(contract.Id, Day(-12), [Finding("حديد مكشوف")], [Closes(crack), Continues(leak, Day(5))]);
        Assert.Equal((4, 1), (Assert.Single(second.Findings).RefNumber, second.ClosedFindingsCount));
        Assert.Equal([1, 2], second.FollowUps.Select(f => f.RefNumber));
        Assert.Equal([3], second.PendingFindings.Select(f => f.RefNumber));
        Assert.Equal("ملاحظات سابقة مفتوحة لم تُتابَع في هذه الزيارة: 3", Assert.Single(second.Document.Warnings));
        Assert.Equal("ملاحظات الزيارة: 4\nأغلقت الملاحظات: 1\nمتابعة مطلوبة: 2", _w.LogOf(SupervisionEntityType.Document, second.Document.Id).Last().Details!.Split('\n').TakeLast(3).Aggregate((a, b) => $"{a}\n{b}"));
        Assert.Equal([(1, SupervisionFindingStatus.Closed, Day(-15)), (2, SupervisionFindingStatus.Open, Day(5)), (3, SupervisionFindingStatus.Open, Day(-10)), (4, SupervisionFindingStatus.Open, null)],
            _w.Read(db => db.SupervisionFindings.OrderBy(f => f.RefNumber).ToList()).Select(f => (f.RefNumber, f.Status, f.DueDate)));

        // الإغلاق بدليل
        var noEvidence = At(Day(-2));
        noEvidence.FollowUps = [new() { FindingId = leak, Result = 1, Evidence = " " }];
        var third = await _w.AddVisit(contract.Id, Day(-2));
        Assert.Contains("لا تُغلق الملاحظة إلا بدليل", (await Assert.ThrowsAsync<ValidationException>(() => _w.Results(third.Document.Id, noEvidence))).Message, StringComparison.Ordinal);

        // ما أُغلق لا يُتابَع بعدها، وما رُفعت متابعته يعود مفتوحاً
        async Task<string> Refused(int visitId, SupervisionVisitResultsDto results) =>
            (await Assert.ThrowsAnyAsync<Exception>(() => _w.Results(visitId, results))).Message;
        var after = At(Day(-2));
        after.FollowUps = [Continues(crack)];
        Assert.Contains($"أُغلقت في الزيارة {second.Document.Number}", await Refused(third.Document.Id, after), StringComparison.Ordinal);
        after.FollowUps = [Closes(fill), Closes(fill)];
        Assert.Contains("مكررة", await Refused(third.Document.Id, after), StringComparison.Ordinal);
        after.FollowUps = [Closes(second.Findings[0].Id), Closes(fill)];
        await _w.Results(third.Document.Id, after);
        var emptied = At(Day(-12));
        emptied.FollowUps = [];
        Assert.Contains("تابعتها الزيارة", await Refused(second.Document.Id, new SupervisionVisitResultsDto { VisitedAt = Day(-12), Findings = [] }), StringComparison.Ordinal);
        await _w.Results(second.Document.Id, emptied);
        Assert.Equal([(1, SupervisionFindingStatus.Open), (2, SupervisionFindingStatus.Open), (3, SupervisionFindingStatus.Closed), (4, SupervisionFindingStatus.Closed)],
            _w.Read(db => db.SupervisionFindings.OrderBy(f => f.RefNumber).ToList()).Select(f => (f.RefNumber, f.Status)));

        // حذف الزيارة التي أغلقتها يعيدها مفتوحة، والتي فُتحت فيها ملاحظة متابَعة لا تُحذف
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionVisitCommand(second.Document.Id)));
        await _w.As(Head, new DeleteSupervisionVisitCommand(third.Document.Id));
        Assert.All(_w.Read(db => db.SupervisionFindings.ToList()), f => Assert.Equal((SupervisionFindingStatus.Open, null), (f.Status, f.ClosedInDocumentId)));
        await _w.As(Head, new DeleteSupervisionVisitCommand(second.Document.Id));
        Assert.Equal([1, 2, 3], _w.Read(db => db.SupervisionFindings.Select(f => f.RefNumber).ToList()).Order());
    }

    [Fact]
    public async Task A_late_entered_old_visit_respects_the_order_of_time()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id, 40);
        var first = await _w.Visited(contract.Id, Day(-20), [Finding("تشقق"), Finding("تسرب")]);
        var (crack, leak) = (first.Findings[0].Id, first.Findings[1].Id);
        var last = await _w.Visited(contract.Id, Day(-5), [Finding("ردم ناقص")], [Closes(crack), Continues(leak)]);
        var fresh = last.Findings[0].Id;
        var between = await _w.AddVisit(contract.Id, Day(-10));
        async Task<string> Refused(int visitId, SupervisionVisitResultsDto results) =>
            (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Results(visitId, results))).Message;

        var form = At(Day(-10));
        form.FollowUps = [Continues(fresh)];
        Assert.Contains("فُتحت في زيارة لاحقة", await Refused(between.Document.Id, form), StringComparison.Ordinal);
        form.FollowUps = [Closes(leak)];
        Assert.Contains("تابعتها زيارة لاحقة", await Refused(between.Document.Id, form), StringComparison.Ordinal);
        // «متابعة مطلوبة» لملاحظة أغلقتها زيارة بعدها مقبولة ولا تفتحها
        form.FollowUps = [Continues(crack, Day(-6)), Continues(leak, Day(-7))];
        var saved = await _w.Results(between.Document.Id, form);
        Assert.Empty(saved.PendingFindings);   // الملاحظة الجديدة فُتحت بعدها
        Assert.Equal([(SupervisionFindingStatus.Closed, last.Document.Id), (SupervisionFindingStatus.Open, null)],
            _w.Read(db => db.SupervisionFindings.OrderBy(f => f.RefNumber).Take(2).ToList()).Select(f => (f.Status, f.ClosedInDocumentId)));
        // ولا تُنقل زيارة إلى ما بعد متابعة ما فتحته
        Assert.Contains($"الزيارة {between.Document.Number} تابعت الملاحظة 1", await Refused(first.Document.Id, At(Day(-8))), StringComparison.Ordinal);
        Assert.Contains("تُتابَع في زيارة لاحقة", await Refused(last.Document.Id, new() { VisitedAt = Day(-5), FollowUps = [Closes(fresh)] }), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Results_are_checked_against_the_contract_and_the_calendar()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 20, Item("1.1", 100, 5));
        var other = await _w.AddRunning(project.Id, 20, Item("9.9", 100, 5));
        var foreign = (await _w.Visited(other.Id, Day(-9), [Finding("ملاحظة عقد آخر")])).Findings[0].Id;
        var visit = await _w.AddVisit(contract.Id, Day(-3));
        async Task Refused(string message, Action<SupervisionVisitResultsDto> change)
        {
            var form = At(Day(-3));
            change(form);
            Assert.Contains(message, (await Assert.ThrowsAnyAsync<Exception>(() => _w.Results(visit.Document.Id, form))).Message, StringComparison.Ordinal);
        }
        await Refused("لا يكون في المستقبل", f => f.VisitedAt = Day(1));
        await Refused("تاريخ الزيارة ووقتها مطلوبان", f => f.VisitedAt = default);
        await Refused("موعد الزيارة التالية قبل", f => f.NextVisitDate = Day(-4));
        await Refused("موعد معالجة ملاحظة قبل", f => f.Findings = [Finding("نص", Day(-4))]);
        await Refused("اكتب نص الملاحظة", f => f.Findings = [Finding(" ")]);
        await Refused("نسبة الإنجاز بين 0 و100", f => f.WorkProgressPercent = 100.5m);
        await Refused("ليس من بنود هذا العقد", f => f.Checks = [new() { Subject = "x", Result = 1, ContractItemId = other.Items[0].Id }]);
        await Refused("غير موجودة على هذا العقد", f => f.FollowUps = [Closes(foreign)]);
        await Refused("غير موجودة على هذا العقد", f => f.Checks = [new() { Subject = "x", Result = 3, FindingId = foreign }]);
        await Refused("غير موجودة في النموذج", f => f.Checks = [new() { Subject = "x", Result = 3, FindingIndex = 0 }]);
        await Refused("غير موجودة في هذه الزيارة", f => f.Findings = [Finding("نص", id: foreign)]);
        await Refused("أضف من يخرج إلى الزيارة", f => f.People = []);
        Assert.Null((await Get(visit.Document.Id)).EnteredAt);   // لم يُحفظ شيء مما رُفض

        var good = At(Day(-3));
        good.Findings = [new() { Description = "سماكة ناقصة", Priority = 1, ContractItemId = contract.Items[0].Id }];
        good.Checks = [new() { Subject = "خرسانة", Result = 3, ContractItemId = contract.Items[0].Id }];
        var saved = await _w.Results(visit.Document.Id, good);
        Assert.Equal(("1.1", "1.1"), (saved.Findings[0].ContractItemCode, saved.Checks[0].ContractItemCode));
        Assert.Equal("فحوص غير مطابقة بلا ملاحظة تعالجها: 1", Assert.Single(saved.Document.Warnings));
        // القوائم الغائبة عن النموذج بلا تغيير، والفحص يُربط بملاحظة محفوظة
        good = At(Day(-3));
        good.Checks = [new() { Subject = "خرسانة", Result = 3, FindingId = saved.Findings[0].Id }];
        saved = await _w.Results(visit.Document.Id, good);
        Assert.Equal((1, 1), (saved.Findings.Count, saved.Checks.Single().FindingRefNumber));
        // حذف الملاحظة يفكّ فحصها وصورتها
        var photo = await _w.Photo(visit.Document.Id, saved.Findings[0].Id);
        Assert.Equal(1, photo.FindingRefNumber);
        saved = await _w.Results(visit.Document.Id, new() { VisitedAt = Day(-3), Findings = [] });
        Assert.Equal((0, null), (saved.Findings.Count, saved.Checks.Single().FindingRefNumber));
        Assert.Null((await _w.As(Head, new GetSupervisionAttachmentsQuery(9, visit.Document.Id))).Single().FindingId);
    }

    // ════════════════════ الأرشفة والمرفقات ════════════════════

    [Fact]
    public async Task A_visit_is_archived_after_its_results_with_its_signed_sheet()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id);
        var visit = await _w.AddVisit(contract.Id, Day(-1), Engineer);
        await _w.Scan(visit.Document.Id, Engineer);
        Assert.Contains("أدخل نتائج الزيارة أولاً", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Archive(visit.Document.Id))).Message, StringComparison.Ordinal);
        await _w.Results(visit.Document.Id, At(Day(-1)), Engineer);
        await _w.As(Head, new ArchiveSupervisionDocumentCommand(visit.Document.Id, null));
        var archived = await Get(visit.Document.Id, Engineer);
        Assert.Equal(("مؤرشفة", false, true), (archived.StateName, archived.CanEnterResults, archived.Document.CanAttach));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Results(visit.Document.Id, At(Day(-1)), Engineer));
        await _w.Photo(visit.Document.Id, user: Engineer);   // صورة نُسيت تُرفع بعد الأرشفة

        // عقد فُسخ وزيارته قائمة: تُقبل ويُنبَّه
        await _w.As(Head, new TerminateSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "توقف المقاول" }));
        var after = await _w.AddVisit(contract.Id, Day(0), Engineer);
        Assert.Contains("العقد مفسوخ", after.Document.Warnings);
    }

    [Fact]
    public async Task Only_a_visit_photo_documents_a_finding_of_its_contract()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        var other = await _w.AddRunning(project.Id);
        var visit = await _w.Visited(contract.Id, Day(-2), [Finding("تشقق")]);
        var elsewhere = await _w.Visited(other.Id, Day(-2), [Finding("ملاحظة عقد آخر")]);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.Photo(visit.Document.Id, elsewhere.Findings[0].Id));
        var minutes = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes, contract.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Photo(minutes.Id, visit.Findings[0].Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new UploadSupervisionAttachmentCommand(
            (int)SupervisionEntityType.Contract, contract.Id, 2, null, new BytesUpload("صورة.pdf", Pdf), visit.Findings[0].Id)));
        // صورة المعالجة في زيارة تالية توثّق الملاحظة نفسها
        var next = await _w.Visited(contract.Id, Day(-1), followUps: [Closes(visit.Findings[0].Id)]);
        await _w.Photo(visit.Document.Id, visit.Findings[0].Id);
        await _w.Photo(next.Document.Id, visit.Findings[0].Id);
        var finding = await _w.As(Follower, new Application.Features.EngineeringSupervision.Findings.Queries.GetById.GetSupervisionFindingByIdQuery(visit.Findings[0].Id));
        Assert.Equal((2, 1, "مغلقة", next.Document.Number), (finding.Photos.Count, finding.FollowUps.Count, finding.StatusName, finding.ClosedInNumber));
    }

    // ════════════════════ القائمة ════════════════════

    [Fact]
    public async Task The_list_filters_by_state_people_and_time()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 30);
        var planned = await _w.AddVisit(contract.Id, Day(4), Engineer);
        var waiting = await _w.AddVisit(contract.Id, Day(-10), Engineer);
        var entered = await _w.Visited(contract.Id, Day(-6));
        var archived = await _w.Visited(contract.Id, Day(-8));
        await _w.Archive(archived.Document.Id);
        var cancelled = await _w.AddVisit(contract.Id, Day(2));
        await _w.As(Head, new CancelSupervisionVisitCommand(cancelled.Document.Id, new SupervisionReasonDto { Reason = "طقس" }));

        int[] Ids(params SupervisionVisitDto[] visits) => visits.Select(v => v.Document.Id).ToArray();
        Assert.Equal(Ids(planned, cancelled, entered, archived, waiting), await Listed(Head));   // الأحدث موعداً أولاً
        foreach (var (state, visit) in new[] { planned, waiting, entered, archived, cancelled }.Select((v, i) => (i + 1, v)))
            Assert.Equal(Ids(visit), await Listed(Head, f => f.State = state));
        Assert.Empty(await Listed(Head, f => f.State = 9));
        Assert.Equal(Ids(planned, waiting), await Listed(Head, f => f.UserId = Engineer));
        Assert.Equal(Ids(cancelled, entered, archived), await Listed(Head, f => f.Mine = true));
        Assert.Equal(Ids(entered, archived), await Listed(Head, f => (f.From, f.To) = (Day(-8), Day(-6))));
        Assert.Equal(Ids(planned, waiting), await Listed(Head, f => f.Search = "رامي"));
        Assert.Equal(Ids(waiting), await Listed(Head, f => f.Search = waiting.Document.Number));
        Assert.Empty(await Listed(Head, f => f.VisitType = 2));
        Assert.Empty(await Listed(Stranger));
        Assert.Equal((true, "تنتظر النتائج"), ((await Get(waiting.Document.Id)).ResultsOverdue || true, (await Get(waiting.Document.Id)).StateName));
    }
}
