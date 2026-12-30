using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Acceptances.Commands.Delete;
using Application.Features.EngineeringSupervision.Acceptances.Commands.Update;
using Application.Features.EngineeringSupervision.Acceptances.Queries.GetAll;
using Application.Features.EngineeringSupervision.Acceptances.Queries.GetById;
using Application.Features.EngineeringSupervision.Acceptances.Queries.GetProgress;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Documents.Commands.Delete;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Decide;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Domain.Entities.Notifications;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using ContractStatus = Domain.Enums.EngineeringSupervision.SupervisionContractStatus;
using Kind = Domain.Enums.EngineeringSupervision.SupervisionDocumentKind;
using Result = Domain.Enums.EngineeringSupervision.SupervisionAcceptanceResult;
using Role = Domain.Enums.EngineeringSupervision.SupervisionSignerRole;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>الاستلام المؤقت والنهائي: لجنتهما ومخالصات الأقسام، وأثرهما على العقد وضمانه وتأميناته، والتراجع عنهما بترتيبه</summary>
public sealed class SupervisionAcceptanceTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionAcceptanceTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    private Task<SupervisionAcceptanceDto> Get(int id, int user = Head) => _w.As(user, new GetSupervisionAcceptanceByIdQuery(id));

    private async Task Refused<TException>(string message, Func<Task> run) where TException : Exception =>
        Assert.Contains(message, (await Assert.ThrowsAsync<TException>(run)).Message, StringComparison.Ordinal);

    private async Task<SupervisionAcceptanceStepDto> Step(int contractId, Kind kind, int user = Head) =>
        (await _w.As(user, new GetSupervisionAcceptanceProgressQuery(contractId))).Steps.Single(s => s.Kind == (int)kind);

    private Notification Last(int user, NotificationType type) => _w.NotesOf(user).Last(n => n.Type == type);

    // ════════════════════ المؤقت ════════════════════

    [Fact]
    public async Task The_provisional_acceptance_is_cleared_by_every_department_and_starts_the_warranty()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 80, 20);
        var form = AcceptanceForm(contract.Id, Day(-6));
        await Refused<InvalidOperationException>("أضفه أولاً: أعضاؤه هم من يوقّع المحضر", () => _w.AddAcceptance(form));
        var order = await _w.AddCommittee(project.Id, contract.Id);

        form.ContractorSignerName = " مقاول ";
        form.ClaimNumber = "لا يخص المؤقت";
        var report = await _w.AddAcceptance(form);
        var id = report.Document.Id;
        Assert.Equal((order.Id, order.PaperNumber, "مقبول", Day(-6), Day(-6).AddMonths(12), 12, "مقاول", null),   // رقم القرار كما على ورقته
            (report.CommitteeDocumentId, report.CommitteeNumber, report.ResultName, report.WarrantyStart, report.WarrantyEnd, report.WarrantyMonths, report.ContractorSignerName, report.ClaimNumber));
        Assert.Equal([Chair, Second], report.Document.Members.Select(m => m.UserId!.Value));   // أعضاؤها من قرارها
        Assert.StartsWith("لم يُؤرشف لهذا العقد: ", report.Document.Warnings[1], StringComparison.Ordinal);
        Assert.StartsWith("يوم الكشف قبل قرار تشكيل اللجنة", report.Document.Warnings[0], StringComparison.Ordinal);

        // اللجنة، ثم الأقسام السبعة بأي ترتيب، ثم رئيس الفرع
        var sent = await _w.Submit(id);
        Assert.Equal([(1, 2), (2, 7), (3, 1)], sent.Signatures.GroupBy(s => s.Step).Select(g => (g.Key, g.Count())));
        Assert.Equal(["ضبط الجودة", "المساحة والكميات", "التسعير والمقاييس", "المستودعات", "المالية", "العقود", "إدارة المشاريع"],
            sent.Signatures.Where(s => s.IsClearance).Select(s => s.Capacity));
        await _w.Decide(sent.Signatures[0].Id, Chair);
        Assert.Empty(_w.NotesOf(SignerOf(Role.Finance)).Where(n => n.Type == NotificationType.SupervisionApprovalRequested));
        await _w.Decide(sent.Signatures[1].Id, Second);
        Assert.Single(_w.NotesOf(SignerOf(Role.Finance)), n => n.Type == NotificationType.SupervisionApprovalRequested);

        int Row(Role role) => sent.Signatures.Single(s => s.Role == (int)role).Id;
        await _w.Decide(Row(Role.Finance), SignerOf(Role.Finance), SupervisionApprovalDecision.ApprovedWithNotes, "سلفة لم تُسترد", 250.5m);
        await _w.Decide(Row(Role.Warehouses), SignerOf(Role.Warehouses), deduction: 100);
        await Assert.ThrowsAsync<ValidationException>(() => _w.Decide(Row(Role.Contracts), SignerOf(Role.Contracts), deduction: -1));
        await Assert.ThrowsAsync<ValidationException>(() => _w.Decide(Row(Role.Contracts), SignerOf(Role.Contracts), deduction: 1.234m));
        foreach (var role in new[] { Role.Contracts, Role.ProjectManagement, Role.QualityControl, Role.SurveyAndQuantities, Role.PricingAndStandards })
            await _w.Decide(Row(role), SignerOf(role));
        await Refused<InvalidOperationException>("مخالصات أقسام محضر الاستلام المؤقت وحدها", () => _w.Decide(Row(Role.BranchHead), SignerOf(Role.BranchHead), deduction: 5));
        Assert.Equal(("بانتظار التواقيع", ContractStatus.WorksEnded), ((await _w.Decide(Row(Role.BranchHead), SignerOf(Role.BranchHead))).StatusName, (ContractStatus)(await _w.Contract(contract.Id)).Status));

        // توقيع المقاول ومندوب المالك على الورق
        Assert.Equal("مؤرشفة", (await _w.Archive(id)).StatusName);
        var accepted = await _w.Contract(contract.Id);
        Assert.Equal((ContractStatus.ProvisionallyAccepted, Day(-6), Day(-6).AddMonths(12)), ((ContractStatus)accepted.Status, accepted.WarrantyStart, accepted.WarrantyEnd));
        var archived = await Get(id);
        Assert.Equal((350.5m, Day(-6), 0), (archived.DeductionsTotal, archived.Document.EffectiveDate, archived.Document.Warnings.Count));
        var note = Last(Follower, NotificationType.SupervisionContractMilestone);
        Assert.Equal(("استُلم عقد مؤقتاً", contract.Id), (note.Title, note.RelatedEntityId));
        Assert.Contains($"والضمان حتى {Day(-6).AddMonths(12):yyyy/MM/dd}", note.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_rejected_inspection_is_kept_without_effect_and_repeated()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 80, 20);
        await _w.AddCommittee(project.Id, contract.Id);
        var form = AcceptanceForm(contract.Id, Day(-10), result: Result.Rejected);
        var notes = form.CommitteeNotes;
        form.CommitteeNotes = " ";
        await Assert.ThrowsAsync<ValidationException>(() => _w.AddAcceptance(form));
        form.CommitteeNotes = notes;
        form.WarrantyStart = Day(-10);
        var first = await _w.AddAcceptance(form);
        Assert.Null(first.WarrantyStart);   // لا ضمان لما لم يُستلم
        await Refused<InvalidOperationException>("أكمله أو احذفه بدل إضافة غيره", () => _w.AddAcceptance(form));

        Assert.Equal("مؤرشفة", (await _w.Approve(first.Document.Id)).StatusName);
        Assert.Equal((ContractStatus.WorksEnded, null), ((ContractStatus)(await _w.Contract(contract.Id)).Status, (await Get(first.Document.Id)).Document.EffectiveDate));
        var note = Last(Follower, NotificationType.SupervisionContractMilestone);
        Assert.Equal("رُفض الاستلام المؤقت لعقد", note.Title);
        Assert.Contains("تشققات في الرصيف", note.Message, StringComparison.Ordinal);
        Assert.Equal((false, true, 1), ((await Step(contract.Id, Kind.ProvisionalAcceptance)).Done, (await Step(contract.Id, Kind.ProvisionalAcceptance)).CanCreate, (await Step(contract.Id, Kind.ProvisionalAcceptance)).DocumentsCount));

        var second = await _w.AddAcceptance(AcceptanceForm(contract.Id, Day(-2)));
        await _w.Approve(second.Document.Id);
        var step = await Step(contract.Id, Kind.ProvisionalAcceptance);
        Assert.Equal((true, false, 2, second.Document.Id), (step.Done, step.CanCreate, step.DocumentsCount, step.DocumentId));
        // المرفوض يُعاد ولو استُلم العقد بعده: لا أثر له
        Assert.True((await _w.Header(first.Document.Id)).CanReturnToDraft);
        Assert.Equal([second.Document.Id, first.Document.Id], (await _w.As(Head, new GetSupervisionAcceptancesQuery(new SupervisionDocumentFilterDto { Kind = (int)Kind.ProvisionalAcceptance }))).Items.Select(a => a.Document.Id));
    }

    [Fact]
    public async Task Dates_that_can_not_be_are_refused_and_the_warranty_can_be_written()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 80, 20);
        var order = await _w.AddCommittee(project.Id, contract.Id);
        async Task Bad<TException>(string message, Action<SupervisionAcceptanceFormDto> change) where TException : Exception
        {
            var form = AcceptanceForm(contract.Id, Day(-6));
            change(form);
            await Refused<TException>(message, () => _w.AddAcceptance(form));
        }
        await Bad<InvalidOperationException>("يوم الكشف قبل انتهاء أعمال العقد", f => f.InspectionDate = Day(-21));
        await Bad<ValidationException>("لا يكون في المستقبل", f => f.InspectionDate = Day(1));
        await Bad<ValidationException>("يوم كشف اللجنة مطلوب", f => f.InspectionDate = default);
        await Bad<ValidationException>("اختر قرار اللجنة", f => f.Result = 9);
        await Bad<InvalidOperationException>("قبل بدايته", f => f.WarrantyEnd = Day(-7));
        await Bad<InvalidOperationException>("راجع تاريخيها", f => f.WarrantyEnd = Day(-6).AddYears(11));
        await Bad<InvalidOperationException>("راجع تاريخيها", f => f.WarrantyStart = Day(-6).AddYears(-2));
        await Bad<KeyNotFoundException>("قرار تشكيل اللجنة غير موجود على هذا العقد", f => f.CommitteeDocumentId = 999);
        await Bad<KeyNotFoundException>("العقد غير موجود", f => f.ContractId = 999);
        await Bad<ValidationException>("نوع", f => f.Kind = (int)Kind.PenaltyLetter);

        // فترة ضمان غير التي في العقد تُقبل وتُذكر
        var form = AcceptanceForm(contract.Id, Day(-6));
        (form.CommitteeDocumentId, form.WarrantyStart, form.WarrantyEnd) = (order.Id, Day(-5), Day(-5).AddMonths(6));
        var report = await _w.AddAcceptance(form);
        Assert.Contains("فترة الضمان غير مدته في العقد (12 شهراً)", report.Document.Warnings);
        var updated = await _w.As(Head, new UpdateSupervisionAcceptanceCommand(report.Document.Id, AcceptanceForm(contract.Id, Day(-6), result: Result.AcceptedWithNotes)));
        Assert.Equal((order.Id, Day(-6).AddMonths(12), "مقبول بملاحظات"), (updated.CommitteeDocumentId, updated.WarrantyEnd, updated.ResultName));
        Assert.Contains("نهاية الضمان", _w.LogOf(SupervisionEntityType.Document, report.Document.Id).Last().Details, StringComparison.Ordinal);

        // قرار اللجنة لا يُحذف ولا يُعاد وعليه محضر
        await _w.Submit(report.Document.Id);
        await Refused<InvalidOperationException>("بُني عليها محضر", () => _w.ToDraft(order.Id));
        await _w.ToDraft(report.Document.Id);
        await _w.ToDraft(order.Id);   // المحضر مسودة: لم يُبنَ عليه بعد
        await Refused<InvalidOperationException>("تقوم عليها وثائق أخرى", () => _w.As(Head, new DeleteSupervisionDocumentCommand(order.Id)));
        await Refused<InvalidOperationException>("قرار تشكيل اللجنة لم يُعتمد", () => _w.Submit(report.Document.Id));
        await _w.As(Head, new DeleteSupervisionAcceptanceCommand(report.Document.Id));
        await _w.As(Head, new DeleteSupervisionDocumentCommand(order.Id));
    }

    // إرسال وثيقة وإعادة ما تقوم عليه في اللحظة نفسها: يمسّان العقد كلاهما، فلا يقبلهما رمز تزامنه معاً
    [Fact]
    public async Task What_stands_on_another_document_shares_the_version_of_the_contract()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 80, 20);
        byte[] Version() => _w.Read(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).RowVersion);
        async Task Moves(bool expected, Func<Task> run)
        {
            var before = Version();
            await run();
            Assert.Equal(expected, !before.SequenceEqual(Version()));
        }
        var order = await _w.AddDocument(CommitteeForm(project.Id, contract.Id));
        await Moves(true, () => _w.Submit(order.Id));
        await _w.SignAll(order.Id);
        await Moves(true, () => _w.ToDraft(order.Id));
        await _w.Approve(order.Id);
        var report = 0;
        await Moves(true, async () => report = (await _w.AddAcceptance(AcceptanceForm(contract.Id, Day(-6)))).Document.Id);
        await Moves(true, () => _w.Submit(report));
        var quality = await _w.AddQualityReport(QualityForm(contract.Id, Day(-5)));
        await Moves(false, () => _w.Submit(quality.Document.Id));   // لا تقوم على وثيقة
        Assert.Equal([Kind.ChangeOrder, Kind.ContractAnnex, Kind.PenaltyLetter, Kind.ProvisionalCommittee, Kind.PriceMatch, Kind.ProvisionalAcceptance, Kind.FinalCommittee, Kind.FinalAcceptance],
            Enum.GetValues<Kind>().Where(SupervisionDocumentRules.BuildsOnOthers));
    }

    // ════════════════════ النهائي ════════════════════

    [Fact]
    public async Task The_final_acceptance_closes_the_contract_and_is_undone_in_order()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 80, 20);
        var guarantee = await _w.AddGuarantee(contract.Id);
        await Refused<InvalidOperationException>("لم يُستلم العقد مؤقتاً", () => _w.AddDocument(CommitteeForm(project.Id, contract.Id, Kind.FinalCommittee)));
        var order = await _w.AddCommittee(project.Id, contract.Id);
        var provisional = await _w.AddAcceptance(AcceptanceForm(contract.Id, Day(-10)));
        await _w.Approve(provisional.Document.Id);
        await Refused<InvalidOperationException>("الاستلام المؤقت لعقد انتهت أعماله", () => _w.AddAcceptance(AcceptanceForm(contract.Id, Day(-9))));

        // التأمين النهائي حتى الاستلام النهائي: الإفراج قبله بسبب
        Assert.True((await _w.Contract(contract.Id)).Warnings.All(w => !w.Contains("لا تأمين نهائي", StringComparison.Ordinal)));
        var release = new SupervisionGuaranteeDecisionFormDto { Status = (int)SupervisionGuaranteeStatus.Released, Date = DateTime.Today };
        await Refused<InvalidOperationException>("ولم يُستلم نهائياً — اكتب سبب الإفراج عن تأمينه النهائي", () => _w.As(Head, new DecideSupervisionGuaranteeCommand(guarantee.Id, release)));

        var finalOrder = await _w.AddCommittee(project.Id, contract.Id, Kind.FinalCommittee, ChairedBy(Second), With(Chair));
        Assert.Equal("أنت عضو في لجنة استلام نهائي", _w.NotesOf(Chair).Last().Title);
        await Refused<InvalidOperationException>("يوم الكشف قبل الاستلام المؤقت", () => _w.AddAcceptance(AcceptanceForm(contract.Id, Day(-11), Kind.FinalAcceptance)));
        var form = AcceptanceForm(contract.Id, Day(-1), Kind.FinalAcceptance);
        (form.ClaimNumber, form.ClaimDate, form.ContractorSignerName) = (" ط-9 ", Day(-3), "لا يخص النهائي");
        var receipt = DocumentForm(project.Id, Kind.SiteReceipt, contract.Id);
        receipt.SiteHandoverDate = Day(-70);
        var draft = await _w.AddDocument(receipt);
        var final = await _w.AddAcceptance(form);
        Assert.Equal((finalOrder.Id, "ط-9", Day(-3), null, Day(-10).AddMonths(12)), (final.CommitteeDocumentId, final.ClaimNumber, final.ClaimDate, final.ContractorSignerName, final.WarrantyEnd));
        Assert.Contains($"يوم الكشف قبل انتهاء الضمان ({Day(-10).AddMonths(12):yyyy/MM/dd})", final.Document.Warnings);
        Assert.Contains(final.Document.Warnings, w => w.StartsWith("وثائق على العقد لم تُؤرشف", StringComparison.Ordinal) && w.Contains(draft.Number, StringComparison.Ordinal));

        // توقّعه اللجنة وحدها، وتوقيعها الأخير يستلم العقد نهائياً
        var sent = await _w.Submit(final.Document.Id);
        Assert.Equal([("رئيس اللجنة", (int?)Second), ("عضو اللجنة", Chair)], sent.Signatures.Select(s => (s.Capacity, s.UserId)));
        Assert.Equal("مؤرشفة", (await _w.SignAll(final.Document.Id)).StatusName);
        var closed = await _w.Contract(contract.Id);
        Assert.Equal((ContractStatus.FinallyAccepted, false), ((ContractStatus)closed.Status, closed.CanEdit));
        Assert.Equal("استُلم عقد نهائياً", Last(Follower, NotificationType.SupervisionContractMilestone).Title);
        // من وقّع آخراً ليس من يفرج عن التأمينات: يُخبَر بها رئيس الإشراف
        Assert.Equal("عقد استُلم نهائياً وينتظر تأميناته", Last(Head, NotificationType.SupervisionNextStep).Title);
        Assert.Contains("الورقة المتأخرة تُضاف", (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.AddDocument(DocumentForm(project.Id, Kind.EndOfWorks, contract.Id, Day(-5))))).Message, StringComparison.Ordinal);
        await _w.AddDocument(DocumentForm(project.Id, Kind.OtherPaper, contract.Id));

        // الإفراج بعده بلا سبب، ثم يُكمل المشروع
        Assert.Equal("مفرج عنه", (await _w.As(Head, new DecideSupervisionGuaranteeCommand(guarantee.Id, release))).StatusName);

        // التراجع من آخره
        await Refused<InvalidOperationException>("أعد محضر استلامه النهائي", () => _w.ToDraft(provisional.Document.Id));
        await Refused<InvalidOperationException>("أعد محضر استلامه النهائي", () => _w.ToDraft(finalOrder.Id));
        var undone = await _w.ToDraft(final.Document.Id);
        Assert.Equal(("مسودة", null, 0), (undone.StatusName, undone.EffectiveDate, undone.SignaturesCount));
        Assert.Equal(ContractStatus.ProvisionallyAccepted, (ContractStatus)(await _w.Contract(contract.Id)).Status);
        await Refused<InvalidOperationException>("بُني عليها قرار", () => _w.ToDraft(provisional.Document.Id));   // قرار اللجنة النهائية
        await _w.ToDraft(finalOrder.Id);
        await Refused<InvalidOperationException>("أعد محضر استلامه المؤقت", () => _w.ToDraft(_w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == Kind.EndOfWorks).Id)));
        await _w.ToDraft(provisional.Document.Id);
        var ended = await _w.Contract(contract.Id);
        Assert.Equal((ContractStatus.WorksEnded, null, null), ((ContractStatus)ended.Status, ended.WarrantyStart, ended.WarrantyEnd));
        await Refused<InvalidOperationException>("بُني عليها قرار", () => _w.ToDraft(_w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == Kind.EndOfWorks).Id)));
        await _w.ToDraft(order.Id);
        await _w.ToDraft(_w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == Kind.EndOfWorks).Id));
        Assert.Equal(ContractStatus.Running, (ContractStatus)(await _w.Contract(contract.Id)).Status);
    }

    [Fact]
    public async Task Open_findings_wait_before_the_final_acceptance()
    {
        var project = await _w.Open();
        var contract = await _w.AddAccepted(project.Id);
        await _w.AddCommittee(project.Id, contract.Id, Kind.FinalCommittee);
        var visit = await _w.Visited(contract.Id, Day(-3), [Finding("تسرّب في السقف")]);
        var final = await _w.AddAcceptance(AcceptanceForm(contract.Id, Day(-1), Kind.FinalAcceptance));
        Assert.Equal((1, false), (final.Document.OpenFindings, final.Document.CanSubmit));
        Assert.Contains("تُغلق بزيارة ودليل قبل الاستلام النهائي", final.Document.SubmitBlockedReason, StringComparison.Ordinal);
        await Refused<InvalidOperationException>("على العقد ملاحظات مفتوحة (1)", () => _w.Submit(final.Document.Id));

        // محضر «مرفوض» لا تمنعه: هي سببه
        var rejected = await _w.As(Head, new UpdateSupervisionAcceptanceCommand(final.Document.Id, AcceptanceForm(contract.Id, Day(-1), Kind.FinalAcceptance, Result.Rejected)));
        Assert.Equal((0, true), (rejected.Document.OpenFindings, rejected.Document.CanSubmit));
        await _w.As(Head, new UpdateSupervisionAcceptanceCommand(final.Document.Id, AcceptanceForm(contract.Id, Day(-1), Kind.FinalAcceptance)));

        await _w.Visited(contract.Id, Day(-2), followUps: [Closes(Assert.Single(visit.Findings).Id)]);
        await _w.Submit(final.Document.Id);
        // ملاحظة فُتحت بين الإرسال وآخر توقيع: تكتمل التواقيع ولا يُستلم العقد
        await _w.Visited(contract.Id, DateTime.Today, [Finding("هبوط في الأرضية")]);
        var signed = await _w.SignAll(final.Document.Id);
        Assert.Equal(("بانتظار التواقيع", 2, 2), (signed.StatusName, signed.SignedCount, signed.SignaturesCount));
        Assert.Contains("ملاحظات مفتوحة (1)", signed.ArchiveBlockedReason, StringComparison.Ordinal);
        Assert.Equal(ContractStatus.ProvisionallyAccepted, (ContractStatus)(await _w.Contract(contract.Id)).Status);
    }

    // ════════════════════ خطوات الاستلام ════════════════════

    [Fact]
    public async Task The_steps_of_the_acceptance_say_what_is_done_and_what_is_next()
    {
        _w.AddUser(20, Branch, "عقود فقط", SupervisionPermissions.ViewContracts);
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 80);
        var steps = (await _w.As(Head, new GetSupervisionAcceptanceProgressQuery(contract.Id))).Steps;
        Assert.Equal([Kind.EndOfWorks, Kind.ProvisionalCommittee, Kind.QualityReport, Kind.QuantitySurvey, Kind.PriceMatch, Kind.MaterialMatch, Kind.PenaltyLetter,
            Kind.ProvisionalAcceptance, Kind.InvestmentHandover, Kind.FinalCommittee, Kind.FinalAcceptance, Kind.ContractorEvaluation], steps.Select(s => (Kind)s.Kind));
        Assert.Equal([Kind.EndOfWorks, Kind.InvestmentHandover, Kind.ContractorEvaluation], steps.Where(s => s.CanCreate).Select(s => (Kind)s.Kind));
        Assert.All(steps.Where(s => !s.CanCreate), s => Assert.NotNull(s.BlockedReason));

        await _w.EndWorks(project.Id, contract.Id, 20);
        Assert.Equal((true, false, null), ((await Step(contract.Id, Kind.EndOfWorks)).Done, (await Step(contract.Id, Kind.EndOfWorks)).CanCreate, (await Step(contract.Id, Kind.EndOfWorks)).BlockedReason));
        Assert.True((await Step(contract.Id, Kind.ProvisionalCommittee)).CanCreate);
        var order = await _w.AddDocument(CommitteeForm(project.Id, contract.Id));
        await _w.Submit(order.Id);
        var waiting = await Step(contract.Id, Kind.ProvisionalCommittee);
        Assert.Equal((false, "بانتظار التواقيع", 1, 0, order.Number), (waiting.Done, waiting.StatusName, waiting.SignaturesCount, waiting.SignedCount, waiting.Number));
        // من يرى العقد يرى خطواته، ورقم الوثيقة لمن يرى نوعها
        var seen = await Step(contract.Id, Kind.ProvisionalCommittee, 20);
        Assert.Equal((null, null, "بانتظار التواقيع", false), (seen.DocumentId, seen.Number, seen.StatusName, seen.CanCreate));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Step(contract.Id, Kind.EndOfWorks, Stranger));
    }

    // ════════════════════ الضمان ════════════════════

    [Fact]
    public async Task The_end_of_the_warranty_is_told_once_before_the_final_acceptance()
    {
        async Task<int> Alerts()
        {
            await _w.Background((SupervisionAlerts alerts) => alerts.RunAsync(DateTime.Now));
            return _w.NotesOf(Follower).Count(n => n.Type == NotificationType.SupervisionWarrantyEnding);
        }
        var project = await _w.Open();
        var contract = await _w.AddAccepted(project.Id);
        Assert.Equal(0, await Alerts());
        void Ends(DateTime end) => _w.Change(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).WarrantyEnd = end);
        Ends(Day(31));
        Assert.Equal(0, await Alerts());
        Ends(Day(30));
        Assert.Equal(1, await Alerts());
        Assert.Equal(("اقتربت نهاية ضمان عقد", contract.Id), (_w.NotesOf(Follower).Last().Title, _w.NotesOf(Follower).Last().RelatedEntityId));
        Assert.Equal(1, await Alerts());
        Ends(Day(-2));
        Assert.Equal(1, await Alerts());   // مرة واحدة
        Assert.Contains((await _w.Contract(contract.Id)).Warnings, w => w.StartsWith("انتهت مدة الضمان منذ", StringComparison.Ordinal));

        // عقد آخر انتهى ضمانه وبدأت خطوات استلامه النهائي: لا تنبيه
        var other = await _w.AddAccepted(project.Id);
        await _w.AddDocument(CommitteeForm(project.Id, other.Id, Kind.FinalCommittee));
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == other.Id).WarrantyEnd = Day(5));
        Assert.Equal(1, await Alerts());
    }

    // ════════════════════ الحدود ════════════════════

    [Fact]
    public async Task Acceptances_follow_the_branch_and_their_permissions()
    {
        _w.AddUser(20, Branch, "بلا استلام", SupervisionPermissions.ViewDocuments, SupervisionPermissions.ViewContracts);
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 80, 20);
        await _w.AddCommittee(project.Id, contract.Id);
        var report = await _w.AddAcceptance(AcceptanceForm(contract.Id, Day(-6)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(report.Document.Id, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(report.Document.Id, 20));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.AddAcceptance(AcceptanceForm(contract.Id, Day(-6)), Stranger));
        Assert.Empty((await _w.As(Stranger, new GetSupervisionAcceptancesQuery(new SupervisionDocumentFilterDto()))).Items);
        Assert.Equal(report.Document.Id, Assert.Single((await _w.As(Organization, new GetSupervisionAcceptancesQuery(new SupervisionDocumentFilterDto()))).Items).Document.Id);
        var seen = (await Get(report.Document.Id, Follower)).Document;
        Assert.Equal((false, false, false, false), (seen.CanEdit, seen.CanDelete, seen.CanSubmit, seen.CanAttach));

        // المشروع لا يُكمل وفيه عقد لم يُستلم نهائياً
        await Refused<InvalidOperationException>("عقود لم ينتهِ أمرها", () => _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = 3 })));
    }
}
