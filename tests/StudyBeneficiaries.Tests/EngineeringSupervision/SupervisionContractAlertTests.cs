using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Visits.Commands.Cancel;
using Application.Features.EngineeringSupervision.Visits.Commands.Update;
using Domain.Entities.Notifications;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>التنبيه الدوري لتنفيذ العقود: مدة العقد، ونتائج زيارة لم تُدخل، وموعد الزيارة التالية، والملاحظات المتأخرة — مرة لكل منها</summary>
public sealed class SupervisionContractAlertTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private Task<int> Run(int daysFromToday = 0) => _w.Background((SupervisionAlerts alerts) => alerts.RunAsync(Day(daysFromToday).AddHours(10)));

    private List<Notification> Told(int user, NotificationType type) => _w.NotesOf(user).Where(n => n.Type == type).ToList();

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(22, 0)]
    [InlineData(23, 25)]
    [InlineData(45, 50)]
    [InlineData(82, 75)]
    [InlineData(83, SupervisionRules.TimeEnding)]
    [InlineData(90, SupervisionRules.TimeEnding)]
    [InlineData(91, SupervisionRules.TimeOver)]
    public void Ninety_days_are_told_at_each_quarter_and_at_the_end(int day, int level) =>
        Assert.Equal(level, SupervisionRules.TimeAlert(Day(0), 90, Day(day)));

    [Fact]
    public void A_short_contract_goes_straight_to_its_end() =>
        Assert.Equal((99, 99, 100), (SupervisionRules.TimeAlert(Day(0), 5, Day(0)), SupervisionRules.TimeAlert(Day(0), 5, Day(5)), SupervisionRules.TimeAlert(Day(0), 5, Day(6))));

    [Fact]
    public async Task Contract_time_is_told_once_at_each_level()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 50);
        List<string> Titles() => Told(Follower, NotificationType.SupervisionContractTime).Select(n => n.Title).ToList();
        await Run();
        await Run();
        var half = Assert.Single(Told(Follower, NotificationType.SupervisionContractTime));   // 25% فاتت: يُرسل الأعلى وحده
        Assert.Equal(("انقضى 50% من مدة عقد", SupervisionKit.ContractNotice, contract.Id), (half.Title, half.RelatedEntityType, half.RelatedEntityId));
        Assert.Contains("بقي 40 يوم", half.Message, StringComparison.Ordinal);
        Assert.Contains($"رقم ع-{contract.Id}", half.Message, StringComparison.Ordinal);
        await Run(20);
        await Run(40);
        await Run(41);
        await Run(90);
        Assert.Equal(["انقضى 50% من مدة عقد", "انقضى 75% من مدة عقد", "اقترب انتهاء مدة عقد", "انتهت مدة عقد وأعماله جارية"], Titles());
        Assert.Contains("ينتهي اليوم", Told(Follower, NotificationType.SupervisionContractTime)[2].Message, StringComparison.Ordinal);

        // المشروع المتوقف وانتهاء الأعمال لا يُنبَّه عن مدتهما
        var stopped = await _w.AddRunning(project.Id, 80);
        var ended = await _w.AddRunning(project.Id, 80);
        await _w.Archive((await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.EndOfWorks, ended.Id, Day(-1)))).Id);
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = (int)SupervisionProjectStatus.Suspended, Reason = "شتاء" }));
        await Run();
        Assert.Equal(4, Titles().Count);
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = (int)SupervisionProjectStatus.Running, Reason = "استئناف" }));
        await Run();
        Assert.Equal((5, stopped.Id), (Titles().Count, Told(Follower, NotificationType.SupervisionContractTime).Last().RelatedEntityId));
    }

    [Fact]
    public async Task Changing_the_commencement_date_starts_the_time_alerts_again()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 30);
        await Run();
        Assert.Single(Told(Follower, NotificationType.SupervisionContractTime));
        var order = _w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == SupervisionDocumentKind.Commencement)).Id;
        await _w.ToDraft(order);
        Assert.Null(_w.Read(db => db.SupervisionContracts.Single(c => c.Id == contract.Id)).TimeAlertPercent);
        await Run();
        Assert.Single(Told(Follower, NotificationType.SupervisionContractTime));   // لا مدة قبل المباشرة
        await _w.Archive(order);
        await Run();
        Assert.Equal(2, Told(Follower, NotificationType.SupervisionContractTime).Count);
    }

    [Fact]
    public async Task Missing_results_are_told_to_whoever_went()
    {
        _w.AddUser(30, Branch, "م. رامي", SupervisionPermissions.EnterVisitResults);
        _w.AddUser(31, Branch, "سائق", "ViewNotifications");
        var contract = await _w.AddRunning((await _w.Open()).Id);
        var visit = await _w.AddVisit(contract.Id, Day(0).AddHours(8), 30, 31);
        var driverOnly = await _w.AddVisit(contract.Id, Day(0).AddHours(9), 31);
        var cancelled = await _w.AddVisit(contract.Id, Day(1), 30);
        await _w.As(Head, new CancelSupervisionVisitCommand(cancelled.Document.Id, new SupervisionReasonDto { Reason = "مطر" }));
        await Run(2);
        Assert.Empty(Told(30, NotificationType.SupervisionVisitResultsDue));
        await Run(3);
        await Run(9);
        var note = Assert.Single(Told(30, NotificationType.SupervisionVisitResultsDue));
        Assert.Equal((SupervisionKit.VisitNotice, visit.Document.Id), (note.RelatedEntityType, note.RelatedEntityId));
        Assert.Empty(Told(31, NotificationType.SupervisionVisitResultsDue));   // لا يستطيع إدخالها
        Assert.Equal(driverOnly.Document.Id, Assert.Single(Told(Follower, NotificationType.SupervisionVisitResultsDue)).RelatedEntityId);

        // موعد جديد يبدأ مهلة جديدة
        await _w.As(Head, new UpdateSupervisionVisitCommand(visit.Document.Id, VisitForm(contract.Id, Day(5), 30)));
        await Run(7);
        Assert.Single(Told(30, NotificationType.SupervisionVisitResultsDue));
        await Run(8);
        Assert.Equal(2, Told(30, NotificationType.SupervisionVisitResultsDue).Count);
    }

    [Fact]
    public async Task The_next_visit_is_told_a_day_before()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id);
        var visit = await _w.Visited(contract.Id, Day(-3), next: Day(4));
        await Run(2);
        Assert.Empty(Told(Follower, NotificationType.SupervisionNextVisitDue));
        await Run(3);
        await Run(4);
        var note = Assert.Single(Told(Follower, NotificationType.SupervisionNextVisitDue));
        Assert.Equal(("حان موعد الزيارة التالية", SupervisionKit.ContractNotice, contract.Id), (note.Title, note.RelatedEntityType, note.RelatedEntityId));

        // تأجيل الموعد يذكّر من جديد، وزيارة مسجّلة بعدها تغني عنه
        await _w.Results(visit.Document.Id, new SupervisionVisitResultsDto { VisitedAt = Day(-3), NextVisitDate = Day(10) });
        var planned = await _w.AddVisit(contract.Id, Day(9));
        await Run(12);
        Assert.Single(Told(Follower, NotificationType.SupervisionNextVisitDue));
        await _w.As(Head, new CancelSupervisionVisitCommand(planned.Document.Id, new SupervisionReasonDto { Reason = "لم تتم" }));
        await Run(12);
        Assert.Equal("فات موعد الزيارة التالية", Told(Follower, NotificationType.SupervisionNextVisitDue).Last().Title);
        Assert.Equal(2, Told(Follower, NotificationType.SupervisionNextVisitDue).Count);
    }

    [Fact]
    public async Task Overdue_findings_are_one_notice_for_the_contract()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 20);
        var visit = await _w.Visited(contract.Id, Day(-9), [Finding("تشقق", Day(-1)), Finding("تسرب", Day(-2)), Finding("ردم", Day(0)), Finding("بلا موعد")]);
        await Run();
        await Run();
        var note = Assert.Single(Told(Follower, NotificationType.SupervisionFindingsOverdue));
        Assert.Contains("2 ملاحظة (1، 2)", note.Message, StringComparison.Ordinal);
        Assert.Equal(contract.Id, note.RelatedEntityId);
        await Run(1);
        Assert.Contains("1 ملاحظة (3)", Told(Follower, NotificationType.SupervisionFindingsOverdue).Last().Message, StringComparison.Ordinal);

        // موعد جديد في زيارة تالية: يُنبَّه إن فات هو أيضاً، والمغلقة لا
        await _w.Visited(contract.Id, Day(0), followUps: [Closes(visit.Findings[0].Id), Continues(visit.Findings[1].Id, Day(3))]);
        await Run(3);
        Assert.Equal(2, Told(Follower, NotificationType.SupervisionFindingsOverdue).Count);
        await Run(4);
        Assert.Contains("1 ملاحظة (2)", Told(Follower, NotificationType.SupervisionFindingsOverdue).Last().Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_a_follower_the_permission_holders_are_told()
    {
        var project = await _w.Open();
        await _w.AddRunning(project.Id, 30);
        _w.Change(db => db.SupervisionProjects.Single().FollowerUserId = null);
        await Run();
        Assert.Single(Told(Head, NotificationType.SupervisionContractTime));
        Assert.Empty(Told(Follower, NotificationType.SupervisionContractTime));
    }
}
