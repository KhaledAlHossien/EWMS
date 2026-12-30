using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Settings.Commands.Update;
using Application.Features.EngineeringSupervision.Settings.Queries.Get;
using Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract;
using Application.Features.EngineeringSupervision.Visits.Commands.Cancel;
using Domain.Entities.Notifications;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>مواعيد خطوات العقد: توقيع فتصديق فأمر مباشرة فبدء المقاول؛ تنبيه واحد قبل كل منها بثلاثة أيام</summary>
public sealed class SupervisionContractStepTests : IDisposable
{
    private const int Signer = 60, Writer = 61;
    private readonly SupervisionWorld _w = new();

    public SupervisionContractStepTests()
    {
        _w.AddUser(Signer, Branch, "موقّع العقود", SupervisionPermissions.SignContract);
        _w.AddUser(Writer, Branch, "كاتب الوثائق", SupervisionPermissions.CreateDocument);
    }

    public void Dispose() => _w.Dispose();

    private Task<int> Run(int day = 0) => _w.Background((SupervisionAlerts alerts) => alerts.RunAsync(Day(day).AddHours(10)));

    private List<Notification> Told(int user) => _w.NotesOf(user).Where(n => n.Type == NotificationType.SupervisionContractStep).ToList();

    private List<string> Titles(int user) => Told(user).Select(n => n.Title).ToList();

    /// <summary>كأن العقد دخل حالته من أيام</summary>
    private void Since(int contractId, int daysAgo) => _w.Change(db => db.SupervisionContracts.Single(c => c.Id == contractId).StatusSince = Day(-daysAgo));

    [Theory]
    [InlineData(4, 5, false)]
    [InlineData(3, 5, true)]
    [InlineData(0, 5, true)]
    [InlineData(-9, 20, true)]    // فات ولم يُنبَّه: مرة
    [InlineData(1, 0, false)]     // بدأت الخطوة اليوم
    public void A_step_is_told_three_days_before_its_deadline(int left, int sinceDays, bool due) =>
        Assert.Equal(due, SupervisionContractStepRules.IsNoticeDue(Day(left), Day(-sinceDays).AddHours(9), Day(0).AddHours(8)));

    [Fact]
    public async Task Each_step_before_the_commencement_is_told_once_to_whoever_does_it()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        await Run(3);
        Assert.Empty(Told(Signer));                       // المهلة 7 أيام
        await Run(4);
        await Run(8);
        Assert.Equal(["اقترب موعد توقيع عقد"], Titles(Signer));
        Assert.Equal(["اقترب موعد توقيع عقد"], Titles(Follower));
        Assert.Empty(Titles(Writer));
        var note = Told(Signer)[0];
        Assert.Equal((SupervisionKit.ContractNotice, contract.Id), (note.RelatedEntityType, note.RelatedEntityId));
        Assert.Contains($"مهلة الخطوة حتى {Day(7):yyyy/MM/dd} (بقي 3 أيام)", note.Message, StringComparison.Ordinal);

        // من تاريخ التوقيع على الورقة: قبل ثمانية أيام، وسُجّل أمس
        contract = await _w.AddContract(project.Id);
        await _w.As(Head, new Application.Features.EngineeringSupervision.Contracts.Commands.Sign.SignSupervisionContractCommand(contract.Id,
            new SupervisionContractSignFormDto { Number = "ع-8", ContractDate = Day(-8) }));
        await Run();
        Assert.Single(Told(Signer));                      // سُجّل اليوم: من سجّله يعرف
        Since(contract.Id, 1);
        await Run();
        await Run(1);
        Assert.Equal("تأخر تصديق عقد", Titles(Signer).Last());
        Assert.Contains("مضت منذ", Told(Signer).Last().Message, StringComparison.Ordinal);
        Assert.Equal(2, Told(Signer).Count);

        // التصديق خطوة جديدة بمهلة جديدة، ولكاتب الوثائق
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).StepAlertAt = Day(0));   // التنبيه السابق أُرسل قبل اليوم
        await _w.Certify(contract.Id);
        await Run(3);
        Assert.Empty(Told(Writer));
        await Run(4);
        await Run(5);
        Assert.Equal(["اقترب موعد أمر مباشرة عقد"], Titles(Writer));
        Assert.Equal(contract.Id, Told(Writer)[0].RelatedEntityId);
    }

    [Fact]
    public async Task A_stopped_project_waits_for_nobody()
    {
        var project = await _w.Open();
        await _w.AddContract(project.Id);
        Task Status(SupervisionProjectStatus status) => _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = (int)status, Reason = "سبب" }));
        await Status(SupervisionProjectStatus.Suspended);
        await Run(6);
        Assert.Empty(Told(Signer));
        await Status(SupervisionProjectStatus.Running);
        await Run(6);
        Assert.Single(Told(Signer));
    }

    [Fact]
    public async Task An_awarded_contract_is_signed_within_the_deadline_of_its_winner()
    {
        await _w.AddOpeningCommittees();
        var (tender, _, _) = await _w.Awarded(TenderForm((await _w.Open()).Id));
        await _w.Notice(tender.Id, Day(20));
        var contract = await _w.As(Head, new CreateSupervisionTenderContractCommand(tender.Id, new SupervisionTenderContractFormDto()));
        List<Notification> Tender(int user) => _w.NotesOf(user).Where(n => n.Type == NotificationType.SupervisionTenderAlert).ToList();
        await Run(16);
        Assert.Empty(Told(Signer).Concat(Tender(Signer)));   // لا مهلة الأيام السبعة
        await Run(17);
        await Run(18);
        Assert.Contains("والعقد لم يُوقَّع بعد", Assert.Single(Tender(Signer)).Message, StringComparison.Ordinal);
        Assert.Empty(Told(Signer));

        // أُعيد الإخطار بمهلة أخرى: تنبيه جديد لها
        var notice = _w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == SupervisionDocumentKind.AwardNotice)).Id;
        await _w.ToDraft(notice);
        Assert.Null(_w.Read(db => db.SupervisionTenders.Single(t => t.Id == tender.Id)).SigningAlertAt);
        await _w.Approve(notice);
        await Run(17);
        Assert.Equal(2, Tender(Signer).Count);
        Assert.Equal(contract.Id, (await _w.Tender(tender.Id)).ContractId);
    }

    [Fact]
    public async Task A_contractor_who_did_not_start_is_told_to_the_follower_until_a_visit_or_a_report_shows_work()
    {
        var project = await _w.Open();
        var idle = await _w.AddRunning(project.Id, 3);
        var seen = await _w.AddRunning(project.Id, 3);
        var counted = await _w.AddRunning(project.Id, 3, new SupervisionContractItemFormDto { Code = "1", Description = "حفر", Unit = "م3", Quantity = 10, UnitPrice = 5 });
        foreach (var contract in new[] { idle, seen, counted }) Since(contract.Id, 3);
        // زيارة رأت الموقع خالياً لا تثبت شيئاً، ولا زيارة أُلغيت
        await _w.Visited(idle.Id, Day(-1));
        await _w.As(Head, new CancelSupervisionVisitCommand((await _w.AddVisit(idle.Id, Day(0))).Document.Id, new SupervisionReasonDto { Reason = "مطر" }));
        var visit = await _w.AddVisit(seen.Id, Day(-1));
        await _w.Results(visit.Document.Id, new SupervisionVisitResultsDto { VisitedAt = Day(-1), WorksInProgress = "حفر الأساسات" });
        await _w.AddQuantities(QuantityForm(counted.Id, Day(-2), Day(-1), (counted.Items[0].Id, 2)));

        await Run();
        Assert.Empty(Told(Follower));                     // مهلة البدء 7 أيام: ينتهي بعد 4
        await Run(1);
        await Run(6);
        var note = Assert.Single(Told(Follower));
        Assert.Equal(("لم يظهر بدء المقاول بالعمل", idle.Id), (note.Title, note.RelatedEntityId));
        Assert.Contains($"بوشر في {Day(-3):yyyy/MM/dd}", note.Message, StringComparison.Ordinal);
        Assert.Empty(Told(Signer).Concat(Told(Writer)));

        // وفي صفحة العقد بعد فوات المهلة وحدها
        const string warning = "ولم يظهر بدء المقاول بالعمل";
        Assert.DoesNotContain((await _w.Contract(idle.Id)).Warnings, x => x.Contains(warning));
        _w.Change(db =>
        {
            foreach (var contract in db.SupervisionContracts) contract.CommencementDate = Day(-8);
        });
        Assert.Contains((await _w.Contract(idle.Id)).Warnings, x => x.Contains(warning));
        Assert.DoesNotContain((await _w.Contract(seen.Id)).Warnings, x => x.Contains(warning));
        Assert.DoesNotContain((await _w.Contract(counted.Id)).Warnings, x => x.Contains(warning));
        await _w.Visited(idle.Id, Day(0), percent: 1);
        Assert.DoesNotContain((await _w.Contract(idle.Id)).Warnings, x => x.Contains(warning));
    }

    [Fact]
    public async Task The_start_days_belong_to_the_branch_and_older_forms_leave_them()
    {
        var before = await _w.As(Head, new GetSupervisionSettingsQuery(null));
        Assert.Equal(7, before.ContractorStartDays);
        SupervisionSettingsFormDto Form(int? days, byte[]? version) => new()
        {
            Terms = before.Terms, StaleProjectDays = 30, VisitEntryDays = 3, ContractorStartDays = days, GuaranteeFirstAlertDays = 30, GuaranteeSecondAlertDays = 15, RowVersion = version
        };
        foreach (var wrong in new[] { 0, 91 })
            Assert.Contains("بين 1 و90", (await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new UpdateSupervisionSettingsCommand(Form(wrong, null))))).Message);
        var saved = await _w.As(Head, new UpdateSupervisionSettingsCommand(Form(14, null)));
        Assert.Equal(14, saved.ContractorStartDays);
        Assert.Contains("مهلة بدء المقاول بعد المباشرة (يوم): 7 ← 14", _w.LogOf(SupervisionEntityType.Settings, Branch).Last().Details);
        Assert.Equal(14, (await _w.As(Head, new UpdateSupervisionSettingsCommand(Form(null, saved.RowVersion)))).ContractorStartDays);

        var contract = await _w.AddRunning((await _w.Open()).Id, 3);
        Since(contract.Id, 3);
        await Run(7);
        Assert.Empty(Told(Follower));
        await Run(8);
        Assert.Single(Told(Follower));
    }
}
