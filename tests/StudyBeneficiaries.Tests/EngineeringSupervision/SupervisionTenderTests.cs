using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Attachments.Commands.Delete;
using Application.Features.EngineeringSupervision.Boqs.Commands.Delete;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Projects.Commands.Delete;
using Application.Features.EngineeringSupervision.Settings.Commands.Update;
using Application.Features.EngineeringSupervision.Settings.Queries.Get;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Features.EngineeringSupervision.Tenders.Commands.Announce;
using Application.Features.EngineeringSupervision.Tenders.Commands.Approve;
using Application.Features.EngineeringSupervision.Tenders.Commands.Cancel;
using Application.Features.EngineeringSupervision.Tenders.Commands.Delete;
using Application.Features.EngineeringSupervision.Tenders.Commands.Extend;
using Application.Features.EngineeringSupervision.Tenders.Commands.Fail;
using Application.Features.EngineeringSupervision.Tenders.Commands.Retender;
using Application.Features.EngineeringSupervision.Tenders.Commands.ReturnToDraft;
using Application.Features.EngineeringSupervision.Tenders.Commands.SetSecretValue;
using Application.Features.EngineeringSupervision.Tenders.Commands.Update;
using Application.Features.EngineeringSupervision.Tenders.Queries.ExportItems;
using Application.Features.EngineeringSupervision.Tenders.Queries.GetAll;
using Application.Features.EngineeringSupervision.Tenders.Queries.GetDefaults;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Path = Domain.Enums.EngineeringSupervision.SupervisionTenderPath;
using Phase = Domain.Enums.EngineeringSupervision.SupervisionTenderPhase;
using Status = Domain.Enums.EngineeringSupervision.SupervisionTenderStatus;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>طلب التعاقد: المسودة وما يملؤها، والاعتماد والإعلان والتمديد، والسعر السري، والفشل والإلغاء وإعادة الطرح، وتنبيهاته</summary>
public sealed class SupervisionTenderTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static async Task<string> Refused(Func<Task> run) => (await Assert.ThrowsAsync<InvalidOperationException>(run)).Message;

    private Task<SupervisionTenderDto> Approve(int id) => _w.As(Head, new ApproveSupervisionTenderCommand(id, new SupervisionStepDto()));

    private List<string> Notes(int user, NotificationType type = NotificationType.SupervisionTenderStep) =>
        _w.NotesOf(user).Where(n => n.Type == type).Select(n => n.Title).ToList();

    private static SupervisionTenderCloseDto Reason(string text = "لا عروض مقبولة") => new() { Reason = text };

    [Fact]
    public async Task A_draft_takes_the_branch_settings_and_their_cards_then_is_edited_until_approved()
    {
        var project = await _w.Open();
        var defaults = await _w.As(Head, new GetSupervisionTenderDefaultsQuery(project.Id, (int)Path.MultiStage));
        Assert.Equal((30, 60m, 70m, 60m, 15), (defaults.OfferValidityDays, defaults.DocsPassScore, defaults.TechnicalPassScore, defaults.TechnicalWeightPercent, defaults.MinAnnouncementDays));
        Assert.Equal((11, "المعدات والآليات"), (defaults.Criteria.Count, defaults.OptionalCriteria.Single().Title));
        var direct = await _w.As(Head, new GetSupervisionTenderDefaultsQuery(project.Id, (int)Path.Direct));
        Assert.Equal((0m, null, 0, 0, 0), (direct.DocsPassScore, direct.TechnicalPassScore, direct.MinAnnouncementDays, direct.Criteria.Count, direct.OptionalCriteria.Count));

        var form = TenderForm(project.Id);
        var tender = await _w.AddTender(form);
        Assert.Matches("^TN-[0-9]{2}-0001$", tender.Number);
        Assert.Equal(("مسودة طلب", 7, 60m, null, 30, 1), (tender.StatusName, tender.Criteria.Count, tender.DocsPassScore, tender.TechnicalPassScore, tender.OfferValidityDays, tender.Attempt));
        Assert.Equal((true, true, true, null, false), (tender.CanEdit, tender.CanDelete, tender.CanApprove, tender.ApprovalProblem, tender.CanAnnounce));
        Assert.Contains("لا تأمين أولي مطلوب مع العروض", tender.Warnings);

        // إلى متعدد المراحل: معاييره الفنية تُضاف، ومعايير الوثائق كما هي
        (form.Path, form.Title, form.EstimatedValue, form.RowVersion) = ((int)Path.MultiStage, "تأهيل الرصيف الشمالي", 12_000, tender.RowVersion);
        var edited = await _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form));
        Assert.Equal((11, 70m, 60m), (edited.Criteria.Count, edited.TechnicalPassScore, edited.TechnicalWeightPercent));
        Assert.Equal(tender.Criteria.Select(c => c.Id), edited.Criteria.Where(c => c.Phase == (int)Phase.Documents).Select(c => c.Id));
        var log = _w.LogOf(SupervisionEntityType.Tender, tender.Id).Last();
        Assert.Contains("الموضوع: تأهيل الرصيف ← تأهيل الرصيف الشمالي", log.Details);
        Assert.Contains("الكلفة التقديرية: تغيّر", log.Details);
        Assert.DoesNotContain("12", log.Details!.Split('\n').Single(l => l.StartsWith("الكلفة")));
        await Assert.ThrowsAsync<SupervisionConflictException>(() => _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form)));

        // معايير يكتبها المستخدم تحل محل البطاقة
        (form.RowVersion, form.Criteria) = (null, [new() { Phase = 1, Title = "سجل", MaxScore = 40, IsMandatory = true }, new() { Phase = 2, Title = "مخططات", MaxScore = 100 }]);
        edited = await _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form));
        Assert.Equal(["سجل", "مخططات"], edited.Criteria.Select(c => c.Title));
        Assert.Equal((false, "مجموع علامات الوثائق (40) أقل من حد النجاح (60)"), (edited.CanApprove, edited.ApprovalProblem));
        Assert.Contains("أقل من حد النجاح", await Refused(() => Approve(tender.Id)));
        (form.Path, form.Criteria) = ((int)Path.Public, [new() { Phase = 2, Title = "مخططات", MaxScore = 100 }]);
        Assert.Contains("بلا معايير لمرحلة", await Refused(() => _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, form))));
    }

    [Fact]
    public async Task Forms_are_checked_and_the_branch_and_permissions_limit_who_sees_what()
    {
        var project = await _w.Open();
        async Task Invalid(string message, Action<SupervisionTenderFormDto> change)
        {
            var form = TenderForm(project.Id);
            change(form);
            Assert.Contains(message, (await Assert.ThrowsAsync<ValidationException>(() => _w.AddTender(form))).Message);
        }
        await Invalid("موضوع التعاقد مطلوب", f => f.Title = " ");
        await Invalid("اختر مسار التعاقد", f => f.Path = 9);
        await Invalid("أقصى مدة للتنفيذ", f => f.MaxDurationDays = 0);
        await Invalid("حدد مشروع الإشراف", f => f.ProjectId = 0);
        await Invalid("الكلفة التقديرية", f => f.EstimatedValue = 0);
        await Invalid("مجموع علامات المرحلة", f => f.Criteria = Enumerable.Range(1, 6).Select(i => new SupervisionTenderCriterionFormDto { Phase = 1, Title = $"م{i}", MaxScore = 100 }).ToList());
        await Invalid("مرحلته: الوثائق أو الفني", f => f.Criteria = [new() { Phase = 3, Title = "سعر", MaxScore = 10 }]);

        var tender = await _w.AddTender(TenderForm(project.Id));
        var seen = await _w.Tender(tender.Id, Follower);   // يعرض فقط، ومعه الأسعار التقديرية والسعر السري
        Assert.Equal((10_000m, false, false), (seen.EstimatedValue, seen.CanEdit, seen.CanApprove));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Tender(tender.Id, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.AddTender(TenderForm(project.Id), Stranger));
        Assert.Equal(1, (await _w.As(Organization, new GetSupervisionTendersQuery(new SupervisionTenderFilterDto()))).TotalCount);
        Assert.Equal(0, (await _w.As(Stranger, new GetSupervisionTendersQuery(new SupervisionTenderFilterDto()))).TotalCount);

        // من لا يرى الكلفة التقديرية لا يمحوها بتعديله، ولا يصله رقم السعر السري
        _w.AddUser(20, Branch, "محرر", SupervisionPermissions.ViewTenders, SupervisionPermissions.EditTender);
        await _w.As(Head, new SetSupervisionTenderSecretValueCommand(tender.Id, new SupervisionTenderSecretValueDto { Value = 9_700 }));
        var form = TenderForm(project.Id);
        form.EstimatedValue = null;
        var byEditor = await _w.As(20, new UpdateSupervisionTenderCommand(tender.Id, form));
        Assert.Equal((null, null, true), (byEditor.EstimatedValue, byEditor.SecretValue, byEditor.HasSecretValue));
        var full = await _w.Tender(tender.Id);
        Assert.Equal((10_000m, 9_700m), (full.EstimatedValue, full.SecretValue));
        Assert.DoesNotContain(_w.LogOf(SupervisionEntityType.Tender, tender.Id), l => (l.Title + l.Details).Contains("9,700") || (l.Title + l.Details).Contains("9700"));

        var filters = new (SupervisionTenderFilterDto Filter, int Count)[]
        {
            (new() { Search = tender.Number }, 1), (new() { Search = "لا شيء" }, 0), (new() { ProjectId = project.Id, Path = (int)Path.Public }, 1), (new() { Status = (int)Status.Failed }, 0)
        };
        foreach (var (filter, count) in filters) Assert.Equal(count, (await _w.As(Head, new GetSupervisionTendersQuery(filter))).TotalCount);
    }

    [Fact]
    public async Task Items_come_from_the_current_boq_and_are_exported_without_prices()
    {
        var project = await _w.Open();
        var old = await _w.AddBoq(project.Id, ("1.1", 10, 5));
        var boq = await _w.AddBoq(project.Id, ("1.1", 10, 5), ("1.2", 20, 7));
        var other = await _w.Open(ProjectForm("E-2"));
        var foreign = await _w.AddBoq(other.Id, ("9", 1, 1));
        SupervisionTenderFormDto With(params (int Id, decimal Quantity)[] items)
        {
            var form = TenderForm(project.Id);
            form.Items = items.Select(i => new SupervisionTenderItemFormDto { BoqItemId = i.Id, Quantity = i.Quantity }).ToList();
            return form;
        }
        var (first, second) = (boq.Items[0].Id, boq.Items[1].Id);
        Assert.Contains("بند مكرر", await Refused(() => _w.AddTender(With((first, 1), (first, 2)))));
        Assert.Contains("أكبر من كمية جدول الكميات (10)", await Refused(() => _w.AddTender(With((first, 11)))));
        Assert.Contains("من النسخة V1", await Refused(() => _w.AddTender(With((old.Items[0].Id, 1)))));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.AddTender(With((foreign.Items[0].Id, 1))));

        var tender = await _w.AddTender(With((second, 20), (first, 4)));
        Assert.Equal([("1.1", 4m, 2), ("1.2", 20m, 2)], tender.Items.Select(i => (i.Code, i.Quantity, i.BoqVersion)));   // بترتيب الجدول
        Assert.Contains("بنود عقد أو عملية تعاقد", await Refused(() => _w.As(Head, new DeleteSupervisionBoqCommand(boq.Id))));

        var file = await _w.As(Follower, new ExportSupervisionTenderItemsQuery(tender.Id));
        Assert.Equal($"{tender.Number}.xlsx", file.FileName);
        var rows = await _w.Background<ISupervisionItemsSpreadsheet, List<SupervisionItemRow>>(s => Task.FromResult(s.Read(file.Content, 100)));
        Assert.Equal(["1.1", "1.2"], rows.Select(r => r.Code));
        Assert.All(rows, r => Assert.True(string.IsNullOrEmpty(r.UnitPrice)));
        Assert.Equal("supervision-tender", _w.Read(db => db.ReportExportLogs.Single().ReportKey));

        // نسخة جديدة من الجدول: بنود الطلب القديمة تبقى، ويُنبَّه عليها
        await _w.AddBoq(project.Id, ("1.1", 10, 5));
        Assert.Contains("بنود من نسخة سابقة من جدول الكميات، والمعمول بها V3", (await _w.Tender(tender.Id)).Warnings);
        Assert.Contains("بسعر إجمالي", await Refused(async () => await _w.As(Head, new ExportSupervisionTenderItemsQuery((await _w.AddTender(TenderForm(project.Id))).Id))));
    }

    [Fact]
    public async Task An_approved_request_is_announced_for_long_enough_or_with_a_written_reason()
    {
        var project = await _w.Open();
        _w.AddUser(21, Branch, "معلن", SupervisionPermissions.AnnounceTender);
        _w.AddUser(22, Branch, "مستلم العروض", SupervisionPermissions.ReceiveBid);
        var bare = TenderForm(project.Id);
        bare.ReservationNumber = null;
        Assert.Contains("لا إعلان بلا اعتماد مالي", await Refused(async () => await Approve((await _w.AddTender(bare)).Id)));
        var direct = TenderForm(project.Id, Path.Direct);
        direct.Justification = null;
        Assert.Contains("مبرر الشراء المباشر", await Refused(async () => await Approve((await _w.AddTender(direct)).Id)));

        var tender = await _w.AddTender(TenderForm(project.Id));
        Task<SupervisionTenderDto> Announce(DateTime opens, DateTime closes, string? reason = null) => _w.As(Head, new AnnounceSupervisionTenderCommand(tender.Id,
            new SupervisionTenderAnnounceDto { OpensAt = opens, ClosesAt = closes, ShortPeriodReason = reason }));
        Assert.Contains("يُعلن الطلب وهي", await Refused(() => Announce(Day(0), Day(20))));
        var approved = await Approve(tender.Id);
        Assert.Equal((true, true, false, false), (approved.CanAnnounce, approved.CanReturnToDraft, approved.CanEdit, approved.CanApprove));
        Assert.Equal(["طلب تعاقد جاهز للإعلان"], Notes(21));
        Assert.Contains("يُعدَّل الطلب وهي مسودة", await Refused(() => _w.As(Head, new UpdateSupervisionTenderCommand(tender.Id, TenderForm(project.Id)))));
        Assert.Contains("تُحذف المسودة فقط", await Refused(() => _w.As(Head, new DeleteSupervisionTenderCommand(tender.Id))));
        Assert.Equal("مسودة طلب", (await _w.As(Head, new ReturnSupervisionTenderCommand(tender.Id, Reason("بند ناقص")))).StatusName);
        await Approve(tender.Id);

        Assert.Contains("أقل من 15", await Refused(() => Announce(Day(0), Day(14))));
        Assert.Contains("بعد بدايته", await Refused(() => Announce(Day(3), Day(3))));
        var announced = await Announce(Day(0), Day(10), "موسم الأمطار");
        Assert.Equal(("استلام العروض", "موسم الأمطار", Day(40)), (announced.StatusName, announced.ShortPeriodReason, announced.OffersValidUntil));
        Assert.Contains(announced.Warnings, x => x.Contains("موسم الأمطار"));
        Assert.Equal((true, true, true, false), (announced.CanExtend, announced.CanReceiveBids, announced.CanFail, announced.CanStartOpening));
        Assert.Equal(["بدأ استلام عروض عملية تعاقد"], Notes(22));

        Task<SupervisionTenderDto> Extend(DateTime closes) => _w.As(Head, new ExtendSupervisionTenderCommand(tender.Id, new SupervisionTenderExtendDto { ClosesAt = closes, Reason = "طلب العارضين" }));
        Assert.Contains("بعد الحالية", await Refused(() => Extend(Day(9))));
        Assert.Equal(Day(20), (await Extend(Day(20))).ClosesAt);
        Assert.Contains("السبب: طلب العارضين", _w.LogOf(SupervisionEntityType.Tender, tender.Id).Last().Details);
        Assert.Contains("لا تُفتح العروض قبله", await Refused(() => _w.StartOpening(tender.Id)));

        // مدة كافية: السبب المكتوب لا يُحفظ
        var enough = await _w.AddTender(TenderForm(project.Id));
        await Approve(enough.Id);
        Assert.Null((await _w.As(Head, new AnnounceSupervisionTenderCommand(enough.Id, new SupervisionTenderAnnounceDto { OpensAt = Day(0), ClosesAt = Day(15), ShortPeriodReason = "خطأ" }))).ShortPeriodReason);
    }

    [Fact]
    public async Task A_failed_tender_is_offered_again_once_and_an_open_one_holds_its_project()
    {
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1.1", 10, 5));
        var form = TenderForm(project.Id, Path.MultiStage);
        (form.InitialGuaranteeAmount, form.Items) = (100, [new() { BoqItemId = boq.Items[0].Id, Quantity = 3 }]);
        var tender = await _w.Announce(form);
        await _w.As(Head, new SetSupervisionTenderSecretValueCommand(tender.Id, new SupervisionTenderSecretValueDto { Value = 9_000 }));
        Assert.Contains("انتهى التقديم بلا عروض — مدّده أو أعلن فشل العملية", (await _w.Tender(tender.Id)).Warnings);
        Assert.Contains("لا عروض لفتحها", await Refused(() => _w.StartOpening(tender.Id)));

        SupervisionProjectStatusFormDto Close(SupervisionProjectStatus status) => new() { Status = (int)status, Reason = "انتهى العمل" };
        Assert.Contains("عمليات تعاقد", await Refused(() => _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, Close(SupervisionProjectStatus.Completed)))));
        Assert.Contains("عمليات تعاقد", await Refused(() => _w.As(Head, new DeleteSupervisionProjectCommand(project.Id))));
        Assert.Equal((1, 1, true), ((await _w.Project(project.Id)).TendersCount, (await _w.Project(project.Id)).OpenTendersCount, (await _w.Project(project.Id)).CanAddTender));

        Assert.Contains("يُعاد طرح ما فشل أو أُلغي", await Refused(() => _w.As(Head, new RetenderSupervisionTenderCommand(tender.Id, new SupervisionStepDto()))));
        var failed = await _w.As(Head, new FailSupervisionTenderCommand(tender.Id, Reason()));
        Assert.Equal(("فاشلة", "لا عروض مقبولة", true, false, 0), (failed.StatusName, failed.ClosingReason, failed.CanRetender, failed.CanCancel, failed.Warnings.Count));
        Assert.Contains("انتهى أمرها", await Refused(() => _w.As(Head, new CancelSupervisionTenderCommand(tender.Id, Reason()))));
        Assert.Contains("لا يُغيَّر سعرها السري", await Refused(() => _w.As(Head, new SetSupervisionTenderSecretValueCommand(tender.Id, new SupervisionTenderSecretValueDto()))));
        Assert.Contains("فشلت عملية تعاقد", Notes(Follower));

        var again = await _w.As(Head, new RetenderSupervisionTenderCommand(tender.Id, new SupervisionStepDto()));
        Assert.Equal((2, tender.Number, "مسودة طلب", false, 100m, 11), (again.Attempt, again.PreviousTenderNumber, again.StatusName, again.HasSecretValue, again.InitialGuaranteeAmount, again.Criteria.Count));
        Assert.Equal((("1.1", 3m), (DateTime?)null), ((again.Items.Single().Code, again.Items.Single().Quantity), again.ClosesAt));
        Assert.Contains(again.Number, await Refused(() => _w.As(Head, new RetenderSupervisionTenderCommand(tender.Id, new SupervisionStepDto()))));
        Assert.Equal((again.Number, false), ((await _w.Tender(tender.Id)).NextTenderNumber, (await _w.Tender(tender.Id)).CanRetender));

        Assert.Equal("ملغاة", (await _w.As(Head, new CancelSupervisionTenderCommand(again.Id, Reason("أُوقف المشروع")))).StatusName);
        await _w.AddFinished(project.Id);
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, Close(SupervisionProjectStatus.Completed)));
        Assert.Contains("يكون", (await Refused(() => _w.AddTender(TenderForm(project.Id)))) + " يكون");
        Assert.False((await _w.Tender(again.Id)).CanRetender);
    }

    [Fact]
    public async Task A_draft_with_attachments_is_kept_until_they_are_removed()
    {
        var tender = await _w.AddTender(TenderForm((await _w.Open()).Id));
        var file = await _w.Attach(SupervisionEntityType.Tender, tender.Id);
        Assert.Contains("للطلب مرفقات", await Refused(() => _w.As(Head, new DeleteSupervisionTenderCommand(tender.Id))));
        Assert.Equal((1, false), ((await _w.Tender(tender.Id)).AttachmentsCount, (await _w.Tender(tender.Id)).CanDelete));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Attach(SupervisionEntityType.Tender, tender.Id, user: Follower));
        await _w.As(Head, new DeleteSupervisionAttachmentCommand(file.Id));
        await _w.As(Head, new DeleteSupervisionTenderCommand(tender.Id));
        Assert.Equal((0, 0), _w.Read(db => (db.SupervisionTenders.Count(), db.SupervisionTenderCriteria.Count())));
        Assert.StartsWith("حذف", _w.LogOf(SupervisionEntityType.Tender, tender.Id).Last().Title);
    }

    [Fact]
    public async Task Alerts_ask_for_a_committee_then_the_opening_each_once_and_again_after_an_extension()
    {
        var project = await _w.Open();
        Task<int> Run(DateTime now) => _w.Background<SupervisionAlerts, int>(a => a.RunAsync(now));
        List<string> Alerts(int user) => Notes(user, NotificationType.SupervisionTenderAlert);
        var tender = await _w.Announce(TenderForm(project.Id), Day(5));
        await Run(Day(2));
        Assert.Empty(Alerts(Follower));

        await Run(Day(4));
        await Run(Day(4));
        Assert.Equal(["لجنة فض العروض لم تُشكَّل"], Alerts(Follower));
        await Run(Day(5).AddHours(1));
        await Run(Day(6));
        Assert.Equal(["لجنة فض العروض لم تُشكَّل", "انتهى تقديم العروض ولم تُفتح"], Alerts(Follower));
        Assert.Contains("انتهى تقديم العروض ولم تُفتح", Alerts(Head));   // صاحب خطوة الفتح

        await _w.As(Head, new ExtendSupervisionTenderCommand(tender.Id, new SupervisionTenderExtendDto { ClosesAt = Day(12), Reason = "قلة العروض" }));
        await _w.AddOpeningCommittees();
        await Run(Day(11));
        Assert.Equal(2, Alerts(Follower).Count);   // صار للفرع لجنة سارية
        await Run(Day(13));
        Assert.Equal(3, Alerts(Follower).Count);
    }

    [Fact]
    public async Task Contracting_settings_belong_to_the_branch_and_older_forms_leave_them()
    {
        var before = await _w.As(Head, new GetSupervisionSettingsQuery(null));
        Assert.Equal((15, 30, 60m, 70m, 60m, 0, 3), (before.Contracting.MinAnnouncementDays, before.Contracting.OfferValidityDays, before.Contracting.DocsPassScore,
            before.Contracting.TechnicalPassScore, before.Contracting.TechnicalWeightPercent, before.Contracting.ObjectionDays, before.Contracting.CommitteeValidityMonths));
        SupervisionSettingsFormDto Form(SupervisionContractingSettingsDto? contracting, byte[]? version) => new()
        {
            Terms = before.Terms, StaleProjectDays = 30, VisitEntryDays = 3, GuaranteeFirstAlertDays = 30, GuaranteeSecondAlertDays = 15, Contracting = contracting, RowVersion = version
        };
        var changed = before.Contracting;
        (changed.MinAnnouncementDays, changed.ObjectionDays) = (10, 5);
        var saved = await _w.As(Head, new UpdateSupervisionSettingsCommand(Form(changed, null)));
        Assert.Equal((10, 5), (saved.Contracting.MinAnnouncementDays, saved.Contracting.ObjectionDays));
        saved = await _w.As(Head, new UpdateSupervisionSettingsCommand(Form(null, saved.RowVersion)));
        Assert.Equal((10, 5), (saved.Contracting.MinAnnouncementDays, saved.Contracting.ObjectionDays));
    }
}
