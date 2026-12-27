using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Findings.Queries.GetById;
using Application.Features.EngineeringSupervision.QualityReports.Commands.Delete;
using Application.Features.EngineeringSupervision.QualityReports.Commands.Update;
using Application.Features.EngineeringSupervision.QualityReports.Queries.GetAll;
using Application.Features.EngineeringSupervision.QualityReports.Queries.GetById;
using Application.Features.EngineeringSupervision.Visits.Queries.GetAll;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Check = Domain.Enums.EngineeringSupervision.SupervisionCheckResult;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>تقرير لجنة الجودة PC_02_02: تقييماته الأربعة، وملاحظاته على العقد نفسه مع ملاحظات الزيارات</summary>
public sealed class SupervisionQualityReportTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionQualityReportTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    private Task<SupervisionQualityReportDto> Get(int id, int user = Head) => _w.As(user, new GetSupervisionQualityReportByIdQuery(id));

    private Task<SupervisionQualityReportDto> Save(int id, SupervisionQualityReportFormDto form) => _w.As(Head, new UpdateSupervisionQualityReportCommand(id, form));

    private Task<SupervisionFindingDto> Finding(int id) => _w.As(Head, new GetSupervisionFindingByIdQuery(id));

    private async Task Refused<TException>(string message, Func<Task> run) where TException : Exception =>
        Assert.Contains(message, (await Assert.ThrowsAsync<TException>(run)).Message, StringComparison.Ordinal);

    [Fact]
    public async Task The_report_opens_findings_and_closes_what_was_treated()
    {
        var contract = await _w.AddEnded((await _w.Open()).Id, 80, 20);
        var visit = await _w.Visited(contract.Id, Day(-30), [SupervisionWorld.Finding("تسرّب"), SupervisionWorld.Finding("تشققات")]);
        var (leak, cracks) = (visit.Findings[0].Id, visit.Findings[1].Id);

        var form = QualityForm(contract.Id, Day(-5).AddHours(11), SupervisionWorld.Finding("عزل ناقص", Day(10), SupervisionFindingPriority.Urgent));
        form.CheckedReferences = [1, 4, 8];
        form.Checks =
        [
            new() { Subject = "الأساسات", Result = (int)Check.ConformingWithNotes },
            new() { Subject = "العزل", Reference = "P_03", Result = (int)Check.NonConforming, FindingIndex = 0 },
            new() { Subject = "السقف", Result = (int)Check.SevereNonConformity, FindingId = leak },
            new() { Subject = "الدهان", Result = (int)Check.NonConforming }
        ];
        form.FollowUps = [Closes(leak)];
        var report = await _w.AddQualityReport(form);

        Assert.Matches(@"^PC0202-\d\d-0001$", report.Document.Number);
        Assert.Equal((0, 1, 2, 1), (report.ConformingCount, report.ConformingWithNotesCount, report.NonConformingCount, report.SevereCount));
        Assert.Equal(["مطابق مع ملاحظات", "غير مطابق جزئياً", "عدم مطابقة جسيمة أو حرجة", "غير مطابق جزئياً"], report.Checks.Select(c => c.ResultName));
        Assert.Equal([null, 3, 1, null], report.Checks.Select(c => c.FindingRefNumber));
        Assert.Equal((1, 1, 3), (report.FindingsCount, report.ClosedFindingsCount, Assert.Single(report.Findings).RefNumber));   // المرجع التالي في العقد
        Assert.Equal([1, 4, 8], report.CheckedReferences);
        Assert.Equal([2], report.PendingFindings.Select(f => f.RefNumber));
        Assert.Contains("فحوص غير مطابقة بلا ملاحظة تعالجها: 1", report.Document.Warnings);
        Assert.Contains("ملاحظات سابقة مفتوحة لم تُتابَع في هذا التقرير: 2", report.Document.Warnings);
        Assert.Equal("ملاحظات التقرير: 3\nأغلقت الملاحظات: 1\nفحوص غير مطابقة: 3", _w.LogOf(SupervisionEntityType.Document, report.Document.Id)[0].Details!.Split('\n', 2)[1]);

        // أُغلقت في التقرير نفسه (وهو يُنشأ معها)، وما بقي على العقد ملاحظتان
        var closed = await Finding(leak);
        Assert.Equal(("مغلقة", report.Document.Id, report.Document.Number, Day(-5).AddHours(11)), (closed.StatusName, closed.ClosedInDocumentId, closed.ClosedInNumber, closed.ClosedAt));
        var followed = (await _w.Contract(contract.Id)).FollowUp;
        Assert.Equal((2, 1), (followed.OpenFindings, followed.UrgentFindings));
        Assert.Equal(Day(-30), followed.LastVisitAt);   // التقرير ليس زيارة إشراف
        Assert.Equal([visit.Document.Id], (await _w.As(Head, new GetSupervisionVisitsQuery(new SupervisionVisitFilterDto { ContractId = contract.Id }))).Items.Select(v => v.Document.Id));

        // زيارة بعده تتابع ما فتحه، وترى ما أغلقه
        await Refused<InvalidOperationException>("أُغلقت في تقرير الجودة", () => _w.Visited(contract.Id, Day(-3), followUps: [Continues(leak)]));
        await _w.Visited(contract.Id, Day(-2), followUps: [Closes(report.Findings[0].Id)]);
        await Refused<InvalidOperationException>("الملاحظة 3 تابعتها الزيارة", () => _w.As(Head, new DeleteSupervisionQualityReportCommand(report.Document.Id)));
        // وزيارة أقدم من التقرير لا تتابع ما فتحه
        var early = await _w.AddVisit(contract.Id, Day(-10));
        await Refused<InvalidOperationException>("فُتحت في زيارة لاحقة", () => _w.Results(early.Document.Id, new SupervisionVisitResultsDto { VisitedAt = Day(-10), FollowUps = [Continues(report.Findings[0].Id)] }));
        Assert.Equal("مفتوحة", (await Finding(cracks)).StatusName);
    }

    [Fact]
    public async Task Editing_and_deleting_the_report_undo_what_it_did()
    {
        var contract = await _w.AddEnded((await _w.Open()).Id, 80, 20);
        var visit = await _w.Visited(contract.Id, Day(-30), [SupervisionWorld.Finding("تسرّب")]);
        var leak = visit.Findings[0].Id;
        var form = QualityForm(contract.Id, Day(-5), SupervisionWorld.Finding("عزل ناقص"));
        form.FollowUps = [Closes(leak)];
        var report = await _w.AddQualityReport(form);
        var id = report.Document.Id;

        // القوائم الغائبة بلا تغيير، والأعضاء كذلك
        var same = await Save(id, new SupervisionQualityReportFormDto { ContractId = contract.Id, DocumentDate = Day(-4), VisitedAt = Day(-5), Recommendations = "يُعالج العزل قبل الاستلام" });
        Assert.Equal((1, 1, 2, 1), (same.Checks.Count, same.Findings.Count, same.Document.Members.Count, same.FollowUps.Count));
        Assert.Equal(("يُعالج العزل قبل الاستلام", 0), (same.Recommendations, same.CheckedReferences.Count));   // المراجع حقل لا قائمة سجلات: تُرسل كاملة
        Assert.Equal("مغلقة", (await Finding(leak)).StatusName);
        Assert.Contains("التوصيات", _w.LogOf(SupervisionEntityType.Document, id).Last().Details, StringComparison.Ordinal);

        // تعديل ملاحظته بمعرّفها، ثم رفع المتابعة: تعود الأولى مفتوحة
        form.Findings = [SupervisionWorld.Finding("عزل ناقص في السطح", Day(3), id: same.Findings[0].Id)];
        form.FollowUps = [];
        form.RowVersion = same.Document.RowVersion;
        var edited = await Save(id, form);
        Assert.Equal((same.Findings[0].Id, "عزل ناقص في السطح", 2), (edited.Findings[0].Id, edited.Findings[0].Description, edited.Findings[0].RefNumber));
        Assert.Equal(("مفتوحة", null), ((await Finding(leak)).StatusName, (await Finding(leak)).ClosedInDocumentId));
        await Assert.ThrowsAsync<SupervisionConflictException>(() => Save(id, form));   // نسخة قديمة

        // تاريخ زيارة قبل فتح ملاحظة يتابعها
        form.RowVersion = null;
        form.FollowUps = [Closes(leak)];
        form.Findings = null;
        form.VisitedAt = Day(-31);
        await Refused<InvalidOperationException>("فُتحت في زيارة لاحقة", () => Save(id, form));

        form.VisitedAt = Day(-5);
        await Save(id, form);
        Assert.Equal("مغلقة", (await Finding(leak)).StatusName);
        await _w.As(Head, new DeleteSupervisionQualityReportCommand(id));
        Assert.Equal("مفتوحة", (await Finding(leak)).StatusName);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Finding(same.Findings[0].Id));
        Assert.Contains("وملاحظاتها: 2", _w.LogOf(SupervisionEntityType.Document, id).Last().Details, StringComparison.Ordinal);
        Assert.Equal(0, _w.Read(db => db.SupervisionVisits.Count(v => v.VisitType == SupervisionVisitType.Quality)));
    }

    [Fact]
    public async Task What_the_form_misses_is_refused()
    {
        var contract = await _w.AddEnded((await _w.Open()).Id, 80, 20);
        async Task Bad<TException>(string message, Action<SupervisionQualityReportFormDto> change) where TException : Exception
        {
            var form = QualityForm(contract.Id, Day(-5));
            change(form);
            await Refused<TException>(message, () => _w.AddQualityReport(form));
        }
        await Bad<ValidationException>("عدم مطابقة جسيمة أو حرجة", f => f.Checks![0].Result = (int)Check.NeedsTest);   // نتيجة زيارة لا تقييم لجنة
        await Bad<ValidationException>("لا يكون في المستقبل", f => f.VisitedAt = Day(1));
        await Bad<ValidationException>("تاريخ الزيارة الميدانية للجنة مطلوب", f => f.VisitedAt = default);
        await Bad<ValidationException>("مرجع غير معروف", f => f.CheckedReferences = [3]);
        await Bad<ValidationException>("قبل زيارة اللجنة", f => f.Findings = [SupervisionWorld.Finding("عزل", Day(-6))]);
        await Bad<ValidationException>("العضو 2", f => f.Members![1] = new() { Role = 2 });
        await Bad<InvalidOperationException>("أضف أعضاء اللجنة وحدّد رئيسها", f => f.Members = null);
        await Bad<InvalidOperationException>("للجنة رئيس واحد", f => f.Members![1].Role = 1);
        await Bad<InvalidOperationException>("موظف مكرر", f => f.Members![1].UserId = Chair);
        await Bad<InvalidOperationException>("الملاحظة المرتبطة به غير موجودة في النموذج", f => f.Checks![0].FindingIndex = 0);
        await Bad<KeyNotFoundException>("ليس من بنود هذا العقد", f => f.Checks![0].ContractItemId = 5);
        await Bad<KeyNotFoundException>("الملاحظة غير موجودة على هذا العقد", f => f.FollowUps = [Closes(77)]);
        var running = await _w.AddRunning(contract.ProjectId, 30);
        await Bad<InvalidOperationException>("لم تنتهِ أعمال العقد", f => f.ContractId = running.Id);
        Assert.Equal(0, _w.Read(db => db.SupervisionFindings.Count()));

        // تقرير بلا فحوص ولا ملاحظات يُحفظ مسودة ولا يُرسل
        var form = QualityForm(contract.Id, Day(-25));
        (form.Checks, form.DocumentDate) = ([], Day(-26));
        var empty = await _w.AddQualityReport(form);
        Assert.Equal((false, "التقرير بلا فحوص ولا ملاحظات — أضف ما كشفت عليه اللجنة"), (empty.Document.CanSubmit, empty.Document.SubmitBlockedReason));
        await Refused<InvalidOperationException>("بلا فحوص ولا ملاحظات", () => _w.Submit(empty.Document.Id));
        Assert.Contains($"زيارة اللجنة قبل انتهاء أعمال العقد ({Day(-20):yyyy/MM/dd})", empty.Document.Warnings);
        Assert.Contains($"تاريخ التقرير قبل زيارة اللجنة ({Day(-25):yyyy/MM/dd})", empty.Document.Warnings);
        form.Checks = [new() { Subject = "الأرضيات", Result = (int)Check.Conforming }];
        await Save(empty.Document.Id, form);
        Assert.Equal("مؤرشفة", (await _w.Approve(empty.Document.Id)).StatusName);
        await Refused<InvalidOperationException>("الوثيقة مؤرشفة", () => Save(empty.Document.Id, form));
    }

    [Fact]
    public async Task Quality_reports_have_their_own_permissions()
    {
        _w.AddUser(20, Branch, "زيارات فقط", SupervisionPermissions.ViewVisits, SupervisionPermissions.CreateVisit);
        var contract = await _w.AddEnded((await _w.Open()).Id, 80, 20);
        var report = await _w.AddQualityReport(QualityForm(contract.Id, Day(-5)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(report.Document.Id, 20));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(report.Document.Id, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.AddQualityReport(QualityForm(contract.Id, Day(-5)), Stranger));
        Assert.Empty((await _w.As(Stranger, new GetSupervisionQualityReportsQuery(new SupervisionDocumentFilterDto()))).Items);
        var listed = Assert.Single((await _w.As(Follower, new GetSupervisionQualityReportsQuery(new SupervisionDocumentFilterDto { ContractId = contract.Id }))).Items);
        Assert.Equal((1, false), (listed.ConformingCount, listed.Document.CanEdit));
        // عضو اللجنة يفتح التقرير قبل دوره وبعده، ولا يعدّله
        await _w.Submit(report.Document.Id);
        Assert.Equal((report.Document.Id, false), ((await Get(report.Document.Id, Chair)).Document.Id, (await Get(report.Document.Id, Chair)).Document.CanEdit));
    }
}
