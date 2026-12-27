using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Attachments.Commands.Delete;
using Application.Features.EngineeringSupervision.Attachments.Commands.Update;
using Application.Features.EngineeringSupervision.Contracts.Commands.Cancel;
using Application.Features.EngineeringSupervision.Contracts.Commands.Delete;
using Application.Features.EngineeringSupervision.Contracts.Commands.ReturnToPreparation;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Documents.Commands.Archive;
using Application.Features.EngineeringSupervision.Documents.Commands.Create;
using Application.Features.EngineeringSupervision.Documents.Commands.Delete;
using Application.Features.EngineeringSupervision.Documents.Commands.ReturnToDraft;
using Application.Features.EngineeringSupervision.Documents.Commands.Update;
using Application.Features.EngineeringSupervision.Documents.Queries.GetAll;
using Application.Features.EngineeringSupervision.Documents.Queries.GetById;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Projects.Commands.Delete;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>وثائق الموقع برأسها: ترقيمها، ما يلزم كل نوع، أرشفتها بصورتها الموقّعة، وأثر المباشرة والانتهاء على العقد</summary>
public sealed class SupervisionDocumentTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private Task<SupervisionDocumentDto> Get(int id, int user = Head) => _w.As(user, new GetSupervisionDocumentByIdQuery(id));

    private async Task<List<int>> Listed(int user, Action<SupervisionDocumentFilterDto>? filter = null)
    {
        var form = new SupervisionDocumentFilterDto();
        filter?.Invoke(form);
        return (await _w.As(user, new GetSupervisionDocumentsQuery(form))).Items.Select(d => d.Id).ToList();
    }

    private static SupervisionDocumentFormDto Committee(int projectId, params SupervisionCommitteeMemberFormDto[] members)
    {
        var form = DocumentForm(projectId, SupervisionDocumentKind.ExecutionCommittee);
        form.Members = [.. members];
        return form;
    }

    private static SupervisionCommitteeMemberFormDto Chairman(string? name = "م. سامر", int? userId = null) =>
        new() { Name = name, UserId = userId, Role = (int)SupervisionCommitteeRole.Chairman, JobTitle = "رئيس قسم" };

    // ════════════════════ الترقيم والنماذج ════════════════════

    [Fact]
    public async Task Every_kind_has_its_own_number_series()
    {
        var project = await _w.Open();
        var contract = await _w.AddCertified(project.Id);
        var yy = DateTime.Now.Year % 100;

        var order = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.Commencement, contract.Id, DateTime.Today));
        Assert.Equal(($"P0202-{yy:D2}-0001", "P_02_02", "محضر تسليم الموقع وأمر المباشرة", "وارد من الفرع التنفيذي", "مسودة"),
            (order.Number, order.PaperCode, order.KindName, order.SourceName, order.StatusName));
        var minutes = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes));
        var second = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes, contract.Id));
        Assert.Equal(($"MM-{yy:D2}-0001", $"MM-{yy:D2}-0002", null), (minutes.Number, second.Number, minutes.PaperCode));
        Assert.Null(minutes.Contract);
        Assert.Equal(contract.Id, second.Contract!.Id);

        // نموذج مرفوض لا يستهلك رقماً
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.AddDocument(new SupervisionDocumentFormDto
        {
            ProjectId = project.Id, Kind = (int)SupervisionDocumentKind.MeetingMinutes, Source = 1, DocumentDate = DateTime.Today
        }));
        Assert.Equal($"MM-{yy:D2}-0003", (await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes))).Number);
        Assert.Equal(["P01-01-0001", "P0202-07-0003", "F01-26-0012", "DR-26-0001", "DOC-26-10000"], new[]
        {
            SupervisionDocumentRules.Number(SupervisionDocumentKind.ExecutionCommittee, 2101, 1),
            SupervisionDocumentRules.Number(SupervisionDocumentKind.Commencement, 2107, 3),
            SupervisionDocumentRules.Number(SupervisionDocumentKind.AreaBook, 2026, 12),
            SupervisionDocumentRules.Number(SupervisionDocumentKind.DailyReport, 2026, 1),
            SupervisionDocumentRules.Number(SupervisionDocumentKind.OtherPaper, 2026, 10000)
        });
    }

    [Fact]
    public async Task Each_kind_says_what_it_misses()
    {
        var project = await _w.Open();
        var contract = await _w.AddCertified(project.Id);
        async Task Refused(string message, SupervisionDocumentKind kind, Action<SupervisionDocumentFormDto> change)
        {
            var form = DocumentForm(project.Id, kind, contract.Id, SupervisionDocumentRules.IsMilestone(kind) ? DateTime.Today : null);
            if (kind == SupervisionDocumentKind.ExecutionCommittee) form.Members = [Chairman()];
            if (kind == SupervisionDocumentKind.SiteReceipt) form.SiteHandoverDate = DateTime.Today;
            await _w.AddDocument(form);   // كما هو مقبول
            change(form);
            var error = await Assert.ThrowsAnyAsync<Exception>(() => _w.AddDocument(form));
            Assert.Contains(message, error.Message, StringComparison.Ordinal);
        }

        await Refused("اختر العقد الذي تخصه الوثيقة", SupervisionDocumentKind.Commencement, f => f.ContractId = null);
        await Refused("تاريخ المباشرة المعتمد مطلوب", SupervisionDocumentKind.Commencement, f => f.EffectiveDate = null);
        await Refused("راجعه", SupervisionDocumentKind.Commencement, f => f.EffectiveDate = DateTime.Today.AddYears(2));
        await Refused("تاريخ انتهاء الأعمال الفعلي مطلوب", SupervisionDocumentKind.EndOfWorks, f => f.EffectiveDate = null);
        await Refused("لا يكون في المستقبل", SupervisionDocumentKind.EndOfWorks, f => f.EffectiveDate = Day(1));
        await Refused("تاريخ استلام الموقع مطلوب", SupervisionDocumentKind.SiteReceipt, f => f.SiteHandoverDate = null);
        await Refused("أضف أعضاء اللجنة وحدّد رئيسها", SupervisionDocumentKind.ExecutionCommittee, f => f.Members = null);
        await Refused("للجنة رئيس واحد", SupervisionDocumentKind.ExecutionCommittee, f => f.Members!.Add(Chairman("م. لؤي")));
        await Refused("حدّد دوره", SupervisionDocumentKind.ExecutionCommittee, f => f.Members![0].Role = 7);
        await Refused("اكتب ملخص الوثيقة", SupervisionDocumentKind.DailyReport, f => f.Summary = "  ");
        await Refused("تاريخ الوثيقة لا يكون في المستقبل", SupervisionDocumentKind.OtherPaper, f => f.DocumentDate = Day(1));
        await Refused("حدّد مصدر الوثيقة", SupervisionDocumentKind.OtherPaper, f => f.Source = 0);
        await Refused("تُضاف من صفحاتها", SupervisionDocumentKind.OtherPaper, f => f.Kind = (int)SupervisionDocumentKind.FieldVisit);
        await Refused("اختر نوع الوثيقة", SupervisionDocumentKind.OtherPaper, f => f.Kind = 99);
        await Refused("العقد غير موجود", SupervisionDocumentKind.OtherPaper, f => f.ContractId = 999);

        // عقد من مشروع آخر، وعقد لم يُوقَّع أو أُلغي
        var other = await _w.Open(ProjectForm("E-2"));
        var otherContract = await _w.AddCertified(other.Id);
        await Refused("ليس من عقود هذا المشروع", SupervisionDocumentKind.Commencement, f => f.ContractId = otherContract.Id);
        var unsigned = await _w.AddContract(project.Id);
        await Refused("الوثائق الميدانية لعقد موقّع", SupervisionDocumentKind.Commencement, f => f.ContractId = unsigned.Id);
        await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes, unsigned.Id));   // محضر اجتماع قبل التوقيع مقبول
        var cancelled = await _w.AddContract(project.Id);
        await _w.As(Head, new CancelSupervisionContractCommand(cancelled.Id, new SupervisionReasonDto { Reason = "أعيد الطرح" }));
        await Refused("ملغى", SupervisionDocumentKind.MeetingMinutes, f => f.ContractId = cancelled.Id);
    }

    [Fact]
    public async Task People_are_branch_employees_or_names_as_written()
    {
        _w.AddUser(20, Branch, "م. هبة");
        var project = await _w.Open();
        var form = Committee(project.Id, Chairman(null, 20), new() { Name = " أبو محمد ", Role = (int)SupervisionCommitteeRole.Member });
        form.People = [new() { Name = " ممثل المالك ", Title = "البلدية" }, new() { UserId = Follower, Name = "يُهمل مع الموظف" }];
        var committee = await _w.AddDocument(form);
        Assert.Equal([(null, "ممثل المالك", "البلدية"), ((int?)Follower, "المتابع", (string?)null)], committee.People.Select(p => (p.UserId, p.Name, p.Title)));
        Assert.Equal([("م. هبة", "رئيس اللجنة"), ("أبو محمد", "عضو")], committee.Members.Select(m => (m.Name, m.RoleName)));

        async Task Refused(string message, params SupervisionPersonFormDto[] people)
        {
            var changed = Committee(project.Id, Chairman());
            changed.People = [.. people];
            Assert.Contains(message, (await Assert.ThrowsAnyAsync<Exception>(() => _w.AddDocument(changed))).Message, StringComparison.Ordinal);
        }
        await Refused("فرع", new SupervisionPersonFormDto { UserId = Stranger });
        await Refused("موظف مكرر", new SupervisionPersonFormDto { UserId = Follower }, new SupervisionPersonFormDto { UserId = Follower });
        await Refused("اختر موظفاً أو اكتب الاسم", new SupervisionPersonFormDto { Title = "مهندس" });

        // موظف عُطّل حسابه بعد توقيعه يبقى على الوثيقة عند تعديلها؛ والقائمة الغائبة بلا تغيير
        _w.Change(db => db.Users.Single(u => u.Id == 20).IsActive = false);
        form.Summary = "ملخص جديد";
        form.People = null;
        var updated = await _w.As(Head, new UpdateSupervisionDocumentCommand(committee.Id, form));
        Assert.Equal(("ملخص جديد", 2, 2), (updated.Summary, updated.People.Count, updated.Members.Count));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.AddDocument(Committee(project.Id, Chairman(null, 20))));
    }

    // ════════════════════ المباشرة والانتهاء ════════════════════

    [Fact]
    public async Task A_commencement_order_starts_the_contract_when_archived_with_its_scan()
    {
        var project = await _w.Open();
        var contract = await _w.AddCertified(project.Id, -12);
        var form = DocumentForm(project.Id, SupervisionDocumentKind.Commencement, contract.Id, Day(-10));
        form.SiteHandoverDate = Day(-10);
        var order = await _w.AddDocument(form);
        Assert.Equal((false, SupervisionDocumentRules.NoScan, SupervisionContractStatus.AwaitingCommencement),
            (order.CanArchive, order.ArchiveBlockedReason, (SupervisionContractStatus)(await _w.Contract(contract.Id)).Status));
        Assert.Equal(SupervisionDocumentRules.NoScan,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new ArchiveSupervisionDocumentCommand(order.Id, null)))).Message);

        // مرفق من نوع آخر ليس صورة الورقة
        await _w.Attach(SupervisionEntityType.Document, order.Id);
        Assert.False((await Get(order.Id)).HasSignedScan);
        await _w.Scan(order.Id);
        Assert.True((await Get(order.Id)).CanArchive);
        var archived = await _w.Archive(order.Id);
        Assert.Equal(("مؤرشفة", false, false, true, null), (archived.StatusName, archived.CanEdit, archived.CanDelete, archived.CanReturnToDraft, archived.ArchiveBlockedReason));

        var running = await _w.Contract(contract.Id);
        Assert.Equal((SupervisionContractStatus.Running, Day(-10), Day(80)), ((SupervisionContractStatus)running.Status, running.CommencementDate, running.PlannedEndDate));
        Assert.Equal((11, 80, 1, 0), (running.FollowUp.ElapsedPercent, running.FollowUp.DaysLeft, running.DocumentsCount, running.DraftDocumentsCount));
        var note = Assert.Single(_w.NotesOf(Follower), n => n.Type == NotificationType.SupervisionContractMilestone);
        Assert.Equal(("بدأت مدة عقد", SupervisionKit.ContractNotice, contract.Id), (note.Title, note.RelatedEntityType, note.RelatedEntityId));
        Assert.Contains($"المباشرة {Day(-10):yyyy/MM/dd} والإنجاز التعاقدي {Day(80):yyyy/MM/dd}", note.Message, StringComparison.Ordinal);
        Assert.Equal(["أضاف محضر تسليم الموقع وأمر المباشرة", "أرشف محضر تسليم الموقع وأمر المباشرة"],
            _w.LogOf(SupervisionEntityType.Document, order.Id).Select(l => l.Title[..l.Title.LastIndexOf(' ')]));

        // أمر ثانٍ للعقد نفسه يُسجَّل مسودة ولا يُؤرشف
        var again = await _w.AddDocument(form);
        await _w.Scan(again.Id);
        Assert.Equal("سُجّلت مباشرة هذا العقد بوثيقة أخرى", (await Get(again.Id)).ArchiveBlockedReason);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Archive(again.Id));
        // ولا يُؤرشف أمر عقد لم يُصدَّق
        var uncertified = await _w.AddContract(project.Id);
        await _w.Sign(uncertified.Id);
        var early = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.Commencement, uncertified.Id, DateTime.Today));
        await _w.Scan(early.Id);
        Assert.Contains("بانتظار التصديق", (await Get(early.Id)).ArchiveBlockedReason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_end_of_works_closes_the_duration_and_both_can_be_undone_in_order()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 100);
        Assert.Equal((10, null, 111), (contract.FollowUp.DelayDays, contract.FollowUp.DaysLeft, contract.FollowUp.ElapsedPercent));
        var orderId = _w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == SupervisionDocumentKind.Commencement).Id);

        var early = DocumentForm(project.Id, SupervisionDocumentKind.EndOfWorks, contract.Id, Day(-101));
        var end = await _w.AddDocument(early);
        await _w.Scan(end.Id);
        Assert.Contains("قبل تاريخ المباشرة", (await Get(end.Id)).ArchiveBlockedReason, StringComparison.Ordinal);
        early.EffectiveDate = Day(-3);
        var late = await _w.As(Head, new UpdateSupervisionDocumentCommand(end.Id, early));
        Assert.Contains("تأخر الانتهاء 7 أيام عن الإنجاز التعاقدي", Assert.Single(late.Warnings), StringComparison.Ordinal);
        await _w.Archive(end.Id);
        var ended = await _w.Contract(contract.Id);
        Assert.Equal(("انتهت الأعمال", Day(-3), 7, (int?)null, 100m), (ended.StatusName, ended.ActualEndDate, ended.FollowUp.DelayDays, ended.FollowUp.DaysLeft, ended.FollowUp.ProgressPercent));
        Assert.Equal(2, _w.NotesOf(Follower).Count(n => n.Type == NotificationType.SupervisionContractMilestone));

        // أمر المباشرة لا يعود قبل كتاب الانتهاء
        Assert.Contains("أعد كتاب الانتهاء إلى مسودة أولاً", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.ToDraft(orderId))).Message, StringComparison.Ordinal);
        Assert.False((await Get(orderId)).CanReturnToDraft);
        var returned = await _w.ToDraft(end.Id);
        Assert.Equal(("مسودة", "خطأ في التاريخ", true), (returned.StatusName, returned.StatusReason, returned.CanEdit));
        Assert.Equal((SupervisionContractStatus.Running, null), ((SupervisionContractStatus)(await _w.Contract(contract.Id)).Status, (await _w.Contract(contract.Id)).ActualEndDate));
        await _w.ToDraft(orderId);
        var waiting = await _w.Contract(contract.Id);
        Assert.Equal((SupervisionContractStatus.AwaitingCommencement, null, 0), ((SupervisionContractStatus)waiting.Status, waiting.CommencementDate, waiting.FollowUp.DelayDays));
        Assert.Contains("لم تُسجَّل مباشرة هذا العقد", (await Get(end.Id)).ArchiveBlockedReason, StringComparison.Ordinal);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.ToDraft(orderId));   // مسودة أصلاً
        await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new ReturnSupervisionDocumentCommand(end.Id, new SupervisionReasonDto())));
    }

    // «النظام لا يرفض وثيقة حدثت في الواقع، بل يؤرشفها وينبّه»
    [Fact]
    public async Task Odd_dates_are_archived_with_a_warning()
    {
        var project = await _w.Open();
        var contract = await _w.AddCertified(project.Id, -3);
        var form = DocumentForm(project.Id, SupervisionDocumentKind.Commencement, contract.Id, Day(-5));
        form.SiteHandoverDate = Day(-1);
        var order = await _w.AddDocument(form);
        Assert.Equal([$"تاريخ الوثيقة قبل توقيع العقد ({Day(-3):yyyy/MM/dd})", $"تاريخ المباشرة قبل تصديق العقد ({Day(-3):yyyy/MM/dd})", "تاريخ تسليم الموقع بعد تاريخ المباشرة"], order.Warnings);
        Assert.Equal("مؤرشفة", (await _w.Archive(order.Id)).StatusName);
        Assert.Equal(Day(-5), (await _w.Contract(contract.Id)).CommencementDate);
    }

    // ════════════════════ المسودة والمؤرشفة ════════════════════

    [Fact]
    public async Task Only_a_draft_changes_and_its_changes_are_logged()
    {
        var project = await _w.Open();
        var form = DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes);
        form.EffectiveDate = DateTime.Today;   // لا يخص النوع فيُهمل
        var minutes = await _w.AddDocument(form);
        Assert.Null(minutes.EffectiveDate);

        form.Summary = "اتفق المجتمعون على موعد الصب";
        form.PaperNumber = " 45/م ";
        form.RowVersion = minutes.RowVersion;
        var updated = await _w.As(Head, new UpdateSupervisionDocumentCommand(minutes.Id, form));
        Assert.Equal("45/م", updated.PaperNumber);
        Assert.Equal(1, _w.LogOf(SupervisionEntityType.Document, minutes.Id).Count(l => l.Action == SupervisionLogAction.Edited));
        Assert.Contains("ص-1 ← 45/م", _w.LogOf(SupervisionEntityType.Document, minutes.Id).Last().Details, StringComparison.Ordinal);
        await _w.As(Head, new UpdateSupervisionDocumentCommand(minutes.Id, new SupervisionDocumentFormDto
        {
            Source = form.Source, DocumentDate = form.DocumentDate, Summary = form.Summary, PaperNumber = form.PaperNumber
        }));
        Assert.Equal(1, _w.LogOf(SupervisionEntityType.Document, minutes.Id).Count(l => l.Action == SupervisionLogAction.Edited));   // بلا تغيير لا سطر

        // النسخة القديمة لا تكتب فوق الجديدة، ولا تُؤرشف
        Assert.Contains("عدّل", (await Assert.ThrowsAsync<SupervisionConflictException>(() => _w.As(Head, new UpdateSupervisionDocumentCommand(minutes.Id, form)))).Message, StringComparison.Ordinal);
        var scan = await _w.Scan(minutes.Id);
        await Assert.ThrowsAsync<SupervisionConflictException>(() => _w.As(Head, new ArchiveSupervisionDocumentCommand(minutes.Id, minutes.RowVersion)));
        Assert.Contains("للوثيقة مرفقات", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionDocumentCommand(minutes.Id)))).Message, StringComparison.Ordinal);

        await _w.Archive(minutes.Id);
        form.RowVersion = null;
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new UpdateSupervisionDocumentCommand(minutes.Id, form)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionDocumentCommand(minutes.Id)));

        // آخر صورة موقّعة لوثيقة مؤرشفة تبقى؛ وتُضاف إليها صور
        async Task Kept(MediatR.IRequest<SupervisionAttachmentDto> request) =>
            Assert.Contains("آخر صورة موقّعة", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, request))).Message, StringComparison.Ordinal);
        await Kept(new UpdateSupervisionAttachmentCommand(scan.Id, new SupervisionAttachmentFormDto { Kind = 3 }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionAttachmentCommand(scan.Id)));
        var clearer = await _w.Scan(minutes.Id);
        await _w.As(Head, new DeleteSupervisionAttachmentCommand(scan.Id));
        Assert.Equal((true, 1), ((await Get(minutes.Id)).HasSignedScan, (await Get(minutes.Id)).AttachmentsCount));

        await _w.ToDraft(minutes.Id);
        await _w.As(Head, new DeleteSupervisionAttachmentCommand(clearer.Id));
        await _w.As(Head, new DeleteSupervisionDocumentCommand(minutes.Id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Get(minutes.Id));
        Assert.StartsWith("حذف محضر اجتماع", _w.LogOf(SupervisionEntityType.Document, minutes.Id).Last().Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_closed_project_and_its_records_stay_as_they_are()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        var minutes = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes, contract.Id));

        // وثيقة على العقد تمنع حذفه وحذف مشروعه
        Assert.Equal((false, 1), ((await _w.Contract(contract.Id)).CanDelete, (await _w.Contract(contract.Id)).DraftDocumentsCount));
        Assert.Contains("وثائق", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionContractCommand(contract.Id)))).Message, StringComparison.Ordinal);
        await _w.As(Head, new CancelSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "أعيد الطرح" }));
        Assert.Equal((false, 1), ((await _w.Project(project.Id)).CanDelete, (await _w.Project(project.Id)).DocumentsCount));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionProjectCommand(project.Id)));

        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = 4, Reason = "أُلغي المشروع" }));
        var seen = await Get(minutes.Id);
        Assert.Equal((false, false, false, false), (seen.CanEdit, seen.CanDelete, seen.CanAttach, seen.CanArchive));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionDocumentCommand(minutes.Id)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Scan(minutes.Id));
    }

    [Fact]
    public async Task A_contract_with_a_commencement_draft_can_still_return_to_preparation()
    {
        var project = await _w.Open();
        var contract = await _w.AddCertified(project.Id);
        var order = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.Commencement, contract.Id, DateTime.Today));
        await _w.Scan(order.Id);
        await _w.As(Head, new ReturnSupervisionContractCommand(contract.Id, new SupervisionReasonDto { Reason = "خطأ في القيمة" }));
        Assert.Contains("قيد الإعداد", (await Get(order.Id)).ArchiveBlockedReason, StringComparison.Ordinal);
    }

    // ════════════════════ الحدود والصلاحيات ════════════════════

    [Fact]
    public async Task Documents_follow_the_branch_and_the_permission_of_their_kind()
    {
        _w.AddUser(20, Branch, "زيارات فقط", SupervisionPermissions.ViewVisits);
        _w.AddUser(21, Branch, "بلا أرشفة", SupervisionPermissions.ViewDocuments, SupervisionPermissions.EditDocument);
        _w.AddUser(22, Branch, "أرشيف", SupervisionPermissions.ViewDocuments, SupervisionPermissions.ArchiveDocument);
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        var minutes = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes));
        var visit = await _w.AddVisit(contract.Id, Day(1));

        // القائمة بأنواع يراها المستخدم وحدها، والتفاصيل كذلك
        Assert.Equal(3, (await Listed(Head)).Count);
        Assert.Equal([visit.Document.Id], await Listed(20));
        Assert.DoesNotContain(visit.Document.Id, await Listed(21));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(minutes.Id, 20));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(visit.Document.Id, 21));
        // وفرع آخر لا يرى شيئاً، ونظرة المؤسسة ترى الكل
        Assert.Empty(await Listed(Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(minutes.Id, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes), Stranger));
        Assert.Equal(3, (await Listed(Organization)).Count);

        // الأرشفة صلاحية مستقلة عن التعديل
        await _w.Scan(minutes.Id);
        Assert.Equal((true, false), ((await Get(minutes.Id, 21)).CanEdit, (await Get(minutes.Id, 21)).CanArchive));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Archive(minutes.Id, 21));
        Assert.Equal((false, true), ((await Get(minutes.Id, 22)).CanEdit, (await Get(minutes.Id, 22)).CanArchive));
        await _w.Archive(minutes.Id, 22);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.ToDraft(minutes.Id, 21));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Archive(visit.Document.Id, 22));   // يؤرشف ما يراه من الأنواع

        // الزيارة لا تُعدَّل من صفحة الوثائق
        Assert.Contains("من صفحته", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionDocumentCommand(visit.Document.Id)))).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_list_filters_and_searches()
    {
        var project = await _w.Open();
        var other = await _w.Open(ProjectForm("E-2"));
        var contract = await _w.AddRunning(project.Id);
        var minutes = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.MeetingMinutes));
        var form = DocumentForm(other.Id, SupervisionDocumentKind.DailyReport);
        (form.Summary, form.PaperNumber, form.Source, form.DocumentDate) = ("صب أساسات الكتلة ب", "ي-77", 1, Day(-20));
        var daily = await _w.AddDocument(form);
        var orderId = Assert.Single(await Listed(Head, f => f.ContractId = contract.Id));

        Assert.Equal([daily.Id], await Listed(Head, f => f.Search = "أساسات"));
        Assert.Equal([daily.Id], await Listed(Head, f => f.Search = "ي-77"));
        Assert.Equal([daily.Id], await Listed(Head, f => f.Search = "E-2"));
        Assert.Equal([minutes.Id], await Listed(Head, f => f.Search = minutes.Number));
        Assert.Equal([daily.Id], await Listed(Head, f => f.ProjectId = other.Id));
        Assert.Equal([minutes.Id], await Listed(Head, f => f.Kind = (int)SupervisionDocumentKind.MeetingMinutes));
        Assert.Equal([orderId], await Listed(Head, f => f.Status = (int)SupervisionDocumentStatus.Archived));
        Assert.Equal([daily.Id], await Listed(Head, f => f.Source = 1));
        Assert.Equal([daily.Id], await Listed(Head, f => f.To = Day(-15)));
        Assert.Equal([minutes.Id], await Listed(Head, f => f.From = DateTime.Today));
        Assert.Equal([minutes.Id, daily.Id], (await Listed(Head, f => f.AwaitingScan = true)).Order());
        Assert.Equal([minutes.Id], await Listed(Head, f => (f.Page, f.PageSize) = (1, 1)));   // الأحدث تاريخاً أولاً
    }
}
