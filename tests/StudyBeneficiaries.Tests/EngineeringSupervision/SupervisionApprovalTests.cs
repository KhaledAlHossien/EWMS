using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Approvals.Queries.GetPending;
using Application.Features.EngineeringSupervision.Contracts.Commands.Terminate;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Documents.Commands.Archive;
using Application.Features.EngineeringSupervision.Documents.Commands.Delete;
using Application.Features.EngineeringSupervision.Documents.Queries.GetPrint;
using Application.Features.EngineeringSupervision.Penalties.Commands.Create;
using Application.Features.EngineeringSupervision.Penalties.Commands.Delete;
using Application.Features.EngineeringSupervision.Penalties.Commands.Update;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Domain.Entities.Notifications;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Decision = Domain.Enums.EngineeringSupervision.SupervisionApprovalDecision;
using Role = Domain.Enums.EngineeringSupervision.SupervisionSignerRole;
using Status = Domain.Enums.EngineeringSupervision.SupervisionDocumentStatus;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>التوقيع الإلكتروني: من يوقّع وبأي ترتيب، والرفض والسحب وإعادة الإرسال، ومن يوقّع على الورق، والأرشفة بآخر توقيع</summary>
public sealed class SupervisionApprovalTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionApprovalTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    /// <summary>كتاب غرامة: يوقّعه قسم العقود ثم رئيس الفرع. مدة العقد 90 يوماً باشر قبل 100 وانتهى قبل 3</summary>
    private async Task<(SupervisionPenaltyDto Letter, SupervisionPenaltyFormDto Form)> Penalty()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 100, 3);
        var form = new SupervisionPenaltyFormDto { ContractId = contract.Id, DocumentDate = DateTime.Today, StatementsTotal = 9_000 };
        return (await _w.As(Head, new CreateSupervisionPenaltyCommand(form)), form);
    }

    private static async Task<string> Refused<TException>(Func<Task> run) where TException : Exception => (await Assert.ThrowsAsync<TException>(run)).Message;

    private List<string> Asked(int user) => _w.NotesOf(user).Where(n => n.Type == NotificationType.SupervisionApprovalRequested).Select(n => n.Message).ToList();

    private Notification Told(int user) => _w.NotesOf(user).Last(n => n.Type == NotificationType.SupervisionDocumentDecided);

    [Fact]
    public async Task A_letter_is_signed_in_order_and_archived_by_the_last_signature()
    {
        var (letter, form) = await Penalty();
        var (id, contracts, branchHead) = (letter.Document.Id, SignerOf(Role.Contracts), SignerOf(Role.BranchHead));
        Assert.Equal((true, true, false, null, null),
            (letter.Document.IsElectronic, letter.Document.CanSubmit, letter.Document.CanArchive, letter.Document.SubmitBlockedReason, letter.Document.ArchiveBlockedReason));
        Assert.Contains("تُرسل للتوقيع أولاً", await Refused<InvalidOperationException>(() => _w.As(Head, new ArchiveSupervisionDocumentCommand(id, null))), StringComparison.Ordinal);

        var sent = await _w.Submit(id);
        Assert.Equal(("بانتظار التواقيع", 2, 0, false, false, true), (sent.StatusName, sent.SignaturesCount, sent.SignedCount, sent.CanEdit, sent.CanSubmit, sent.CanReturnToDraft));
        Assert.Equal("لم تكتمل التواقيع (بقي 2)", sent.ArchiveBlockedReason);
        Assert.Equal([("العقود", 1, true), ("رئيس الفرع", 2, false)], sent.Signatures.Select(s => (s.Capacity, s.Step, s.CanDecide)));   // لرئيس الإشراف هنا كل الصلاحيات
        Assert.Equal(["رئيس الإشراف", "موقّع العقود"], sent.Signatures[0].Holders);
        Assert.Null(sent.Signatures[1].Holders);   // لم يحن دوره
        Assert.Contains(letter.Document.Number, Assert.Single(Asked(contracts)), StringComparison.Ordinal);
        Assert.Empty(Asked(branchHead));
        Assert.Empty(Asked(Head));   // أرسلها بنفسه

        // قبل دوره، وبغير صفته، ومن لا علاقة له بها، والتعديل أثناء التوقيع
        var (first, second) = (sent.Signatures[0].Id, sent.Signatures[1].Id);
        Assert.Contains("لم يحن دور هذا التوقيع", await Refused<InvalidOperationException>(() => _w.Decide(second, branchHead)), StringComparison.Ordinal);
        Assert.Equal("لا تملك صلاحية التوقيع بصفة «العقود»", await Refused<UnauthorizedAccessException>(() => _w.Decide(first, branchHead)));
        Assert.Contains("لا تملك صلاحية عرض", await Refused<UnauthorizedAccessException>(() => _w.Decide(first, SignerOf(Role.Finance))), StringComparison.Ordinal);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Decide(first, Stranger));
        Assert.Contains("بانتظار التواقيع", await Refused<InvalidOperationException>(() => _w.As(Head, new UpdateSupervisionPenaltyCommand(id, form))), StringComparison.Ordinal);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionPenaltyCommand(id)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Submit(id));

        var half = await _w.Decide(first, contracts, Decision.ApprovedWithNotes, " راجعنا الأيام ");
        Assert.Equal((1, "موافق بملاحظات", "راجعنا الأيام", "موقّع العقود", $"Role-{contracts}", false),
            (half.SignedCount, half.Signatures[0].DecisionName, half.Signatures[0].Note, half.Signatures[0].SignerName, half.Signatures[0].JobTitle, half.Signatures[0].HasSignature));
        Assert.Single(Asked(branchHead));
        Assert.Contains("وُقّع هذا السطر مسبقاً: موافق بملاحظات", await Refused<InvalidOperationException>(() => _w.Decide(first, contracts)), StringComparison.Ordinal);

        var done = await _w.Decide(second, branchHead);
        Assert.Equal(("مؤرشفة", 2, false, (string?)null), (done.StatusName, done.SignedCount, done.NeedsScan, done.ArchiveBlockedReason));
        Assert.Contains("اكتملت تواقيعها وأُرشفت", Told(Head).Message, StringComparison.Ordinal);
        Assert.Equal("غرامة تأخير على مقاول", Assert.Single(_w.NotesOf(SignerOf(Role.Finance))).Title);
        Assert.Equal(["أضاف", "أرسل للتوقيع", "وقّع", "وقّع", "أرشف"],
            _w.LogOf(SupervisionEntityType.Document, id).Select(l => l.Title[..l.Title.IndexOf(" كتاب", StringComparison.Ordinal)]));
        Assert.Contains("بصفة: العقود\nالقرار: موافق بملاحظات\nالملاحظة: راجعنا الأيام", _w.LogOf(SupervisionEntityType.Document, id)[2].Details, StringComparison.Ordinal);
        // من وقّعها يبقى يراها، ولو لم يملك عرض نوعها
        Assert.Equal(id, (await _w.Header(id, contracts)).Id);
    }

    [Fact]
    public async Task A_rejected_letter_returns_to_its_author_and_all_sign_it_again()
    {
        var (letter, form) = await Penalty();
        var (id, contracts, branchHead) = (letter.Document.Id, SignerOf(Role.Contracts), SignerOf(Role.BranchHead));
        var sent = await _w.Submit(id);
        await _w.Decide(sent.Signatures[0].Id, contracts);
        Assert.Contains("اكتب سبب الرفض", (await Assert.ThrowsAsync<ValidationException>(() => _w.Decide(sent.Signatures[1].Id, branchHead, Decision.Rejected, " "))).Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<ValidationException>(() => _w.Decide(sent.Signatures[1].Id, branchHead, Decision.ApprovedWithNotes));
        await Assert.ThrowsAsync<ValidationException>(() => _w.Decide(sent.Signatures[1].Id, branchHead, Decision.Pending));

        await _w.Decide(sent.Signatures[1].Id, branchHead, Decision.Rejected, "أيام المطر مبررة");
        var rejected = await _w.Header(id);
        Assert.Equal(("مرفوضة", "أيام المطر مبررة", true, true, false, false), (rejected.StatusName, rejected.StatusReason, rejected.CanEdit, rejected.CanSubmit, rejected.CanArchive, rejected.CanReturnToDraft));
        Assert.Equal(["موافق", "مرفوض"], rejected.Signatures.Select(s => s.DecisionName));   // يبقى قرارها ظاهراً حتى تُعدَّل
        Assert.Equal("رُفضت وثيقة إشراف أعددتها", Told(Head).Title);
        Assert.Contains("رئيس الفرع: أيام المطر مبررة", Told(Head).Message, StringComparison.Ordinal);
        Assert.Contains("الوثيقة مرفوضة", await Refused<InvalidOperationException>(() => _w.Decide(sent.Signatures[1].Id, branchHead)), StringComparison.Ordinal);
        Assert.Contains("تُعدَّل وتُرسل من جديد", await Refused<InvalidOperationException>(() => _w.ToDraft(id)), StringComparison.Ordinal);

        // إرسالها كما هي: توقيعات جديدة من أولها، والقديمة لم تعد مطلوبة
        var again = await _w.Submit(id);
        Assert.Equal((0, 2), (again.SignedCount, again.Signatures.Count));
        Assert.Contains("لم يعد مطلوباً", await Refused<KeyNotFoundException>(() => _w.Decide(sent.Signatures[0].Id, contracts)), StringComparison.Ordinal);
        await _w.Decide(again.Signatures[0].Id, contracts, Decision.Rejected, "التاريخ خطأ");

        // أو تعديلها أولاً: تعود مسودة بلا تواقيع
        form.PaperNumber = "ص-9";
        var edited = await _w.As(Head, new UpdateSupervisionPenaltyCommand(id, form));
        Assert.Equal(("مسودة", 0, 0), (edited.Document.StatusName, edited.Document.SignaturesCount, edited.Document.Signatures.Count));
        Assert.Equal("مؤرشفة", (await _w.Approve(id)).StatusName);
        Assert.Equal(3, Asked(contracts).Count);
    }

    [Fact]
    public async Task What_waits_for_signatures_can_be_withdrawn()
    {
        _w.AddUser(20, Branch, "محرر الغرامات", SupervisionPermissions.ViewPenalties, SupervisionPermissions.EditPenalty);
        _w.AddUser(21, Branch, "قارئ الغرامات", SupervisionPermissions.ViewPenalties);
        var (letter, _) = await Penalty();
        var id = letter.Document.Id;
        var sent = await _w.Submit(id, 20);
        await _w.Decide(sent.Signatures[0].Id, SignerOf(Role.Contracts));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.ToDraft(id, 21));
        Assert.True((await _w.Header(id, 20)).CanReturnToDraft);
        var draft = await _w.ToDraft(id, 20);   // من يعدّلها يسحبها ولو لم يملك الأرشفة
        Assert.Equal(("مسودة", "خطأ في التاريخ", 0), (draft.StatusName, draft.StatusReason, draft.Signatures.Count));
        Assert.StartsWith("سحب من التوقيع: كتاب", _w.LogOf(SupervisionEntityType.Document, id).Last().Title, StringComparison.Ordinal);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.Decide(sent.Signatures[1].Id, SignerOf(Role.BranchHead)));

        // والمؤرشفة لمن يؤرشف وحده، ومن لا يعدّل لا يرسل
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Submit(id, 21));
        await _w.Approve(id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.ToDraft(id, 20));
        Assert.Equal("مسودة", (await _w.ToDraft(id)).StatusName);
        await _w.As(Head, new DeleteSupervisionPenaltyCommand(id));
    }

    [Fact]
    public async Task Members_with_the_permission_sign_in_the_system_and_the_others_on_paper()
    {
        _w.AddUser(20, Branch, "م. بلا توقيع", SupervisionPermissions.ViewQualityReports);
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id);
        SupervisionCommitteeMemberFormDto[] members = [ChairedBy(Chair), With(Second), With(20), With(null, "ممثل البلدية")];

        // قرار التشكيل يوقّعه رئيس الفرع وحده، ويُخبَر به من يوقّع محاضرها ومن يعدّها
        var order = await _w.AddCommittee(project.Id, contract.Id, SupervisionDocumentKind.ProvisionalCommittee, members);
        Assert.Equal([true, true, false, false], order.Members.Select(m => m.SignsElectronically));
        Assert.Equal("مؤرشفة", order.StatusName);
        var note = Assert.Single(_w.NotesOf(Chair));
        Assert.Equal(("أنت عضو في لجنة استلام مؤقت", SupervisionKit.DocumentNotice, order.Id), (note.Title, note.RelatedEntityType, note.RelatedEntityId));
        Assert.Empty(_w.NotesOf(20));
        Assert.Equal(order.Id, (await _w.Header(order.Id, Chair)).Id);   // يفتح القرار الذي سُمّي فيه من إشعاره
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Header(order.Id, 20));

        var form = QualityForm(contract.Id, Day(-2));
        form.Members = [.. members];
        var report = await _w.AddQualityReport(form);
        var sent = await _w.Submit(report.Document.Id);
        Assert.Equal((4, 2, true), (sent.Members.Count, sent.PaperSigners, sent.NeedsScan));
        Assert.Equal([("رئيس اللجنة", (int?)Chair), ("عضو اللجنة", Second), ("رئيس الفرع", null)], sent.Signatures.Select(s => (s.Capacity, s.UserId)));

        // سطر العضو له وحده، ولو ملك غيره كل الصلاحيات؛ ويوقّع الأعضاء بأي ترتيب
        Assert.Contains("يوقّعه صاحبه وحده", await Refused<UnauthorizedAccessException>(() => _w.Decide(sent.Signatures[0].Id, Head)), StringComparison.Ordinal);
        Assert.Contains("يوقّعه صاحبه وحده", await Refused<UnauthorizedAccessException>(() => _w.Decide(sent.Signatures[0].Id, Second)), StringComparison.Ordinal);
        await _w.Decide(sent.Signatures[1].Id, Second);
        Assert.Contains("لم يحن دور", await Refused<InvalidOperationException>(() => _w.Decide(sent.Signatures[2].Id, SignerOf(Role.BranchHead))), StringComparison.Ordinal);
        await _w.Decide(sent.Signatures[0].Id, Chair);
        var signed = await _w.Decide(sent.Signatures[2].Id, SignerOf(Role.BranchHead));

        // اكتملت التواقيع وبقيت صورة من وقّعوا على الورق
        Assert.Equal(("بانتظار التواقيع", 3, 3, SupervisionDocumentRules.NoScan), (signed.StatusName, signed.SignedCount, signed.SignaturesCount, signed.ArchiveBlockedReason));
        Assert.Equal("اكتملت تواقيع وثيقة إشراف أعددتها", Told(Head).Title);
        Assert.Contains("بقي لأرشفتها: ارفع صورة", Told(Head).Message, StringComparison.Ordinal);
        Assert.Equal(SupervisionDocumentRules.NoScan, await Refused<InvalidOperationException>(() => _w.As(Head, new ArchiveSupervisionDocumentCommand(sent.Id, null))));
        await _w.Scan(sent.Id);
        Assert.Equal("مؤرشفة", (await _w.As(Head, new ArchiveSupervisionDocumentCommand(sent.Id, null))).StatusName);
    }

    [Fact]
    public async Task A_member_who_can_no_longer_sign_moves_to_paper_when_sent_again()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id);
        var report = await _w.AddQualityReport(QualityForm(contract.Id, Day(-2)));
        var sent = await _w.Submit(report.Document.Id);
        Assert.False(sent.NeedsScan);
        _w.Change(db => db.Users.Single(u => u.Id == Second).IsActive = false);
        // توقيعه ما زال مطلوباً: تُسحب وتُرسل من جديد، فيوقّع على الورق
        Assert.Equal(3, (await _w.Header(sent.Id)).SignaturesCount);
        await _w.ToDraft(sent.Id);
        var again = await _w.Submit(sent.Id);
        Assert.Equal((2, 1, true), (again.SignaturesCount, again.PaperSigners, again.NeedsScan));

        // كل اللجنة على الورق: تبقى تواقيع المناصب
        _w.Change(db => db.Users.Single(u => u.Id == Chair).IsActive = false);
        await _w.ToDraft(sent.Id);
        var paper = await _w.Submit(sent.Id);
        Assert.Equal([("رئيس الفرع", 1)], paper.Signatures.Select(s => (s.Capacity, s.Step)));
        await _w.Scan(sent.Id);
        Assert.Equal("مؤرشفة", (await _w.SignAll(sent.Id)).StatusName);
    }

    [Fact]
    public async Task The_signature_of_the_moment_is_what_is_printed()
    {
        const string old = "data:image/png;base64,b2xk", changed = "data:image/png;base64,bmV3";
        _w.SaveSignature(SignerOf(Role.Contracts), old);
        var (letter, _) = await Penalty();
        var done = await _w.Approve(letter.Document.Id);
        _w.SaveSignature(SignerOf(Role.Contracts), changed);

        var print = await _w.As(Head, new GetSupervisionDocumentPrintQuery(done.Id));
        Assert.Equal([(true, old), (false, null)], print.Signatures.Select(s => (s.Signature.HasSignature, s.Image)));
        Assert.All(print.Signatures, s => Assert.Matches(@"^14\d\d/\d\d/\d\d$", s.DecidedAtHijri));
        Assert.Equal(("الإشراف الهندسي", "البلدية", "تنفيذ دمشق", "دمشق", Day(-3)), (print.BranchName, print.OwnerName, print.ExecutingBranchName, print.GovernorateName, print.EndOfWorksDate));
        Assert.Equal(done.Number, print.Document.Number);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(SignerOf(Role.Finance), new GetSupervisionDocumentPrintQuery(done.Id)));
    }

    [Fact]
    public async Task What_waits_for_me_is_listed_when_my_turn_comes()
    {
        async Task<List<string>> Pending(int user) => (await _w.As(user, new GetPendingSupervisionApprovalsQuery(1, 20))).Items.Select(i => $"{i.Capacity}: {i.DocumentNumber}").ToList();
        var (letter, _) = await Penalty();
        var (contracts, branchHead) = (SignerOf(Role.Contracts), SignerOf(Role.BranchHead));
        Assert.Empty(await Pending(contracts));
        var sent = await _w.Submit(letter.Document.Id);
        Assert.Equal([$"العقود: {sent.Number}"], await Pending(contracts));
        Assert.Empty(await Pending(branchHead));
        Assert.Empty(await Pending(Stranger));   // صفته في فرع آخر
        Assert.Equal([$"العقود: {sent.Number}"], await Pending(Organization));

        var row = Assert.Single((await _w.As(contracts, new GetPendingSupervisionApprovalsQuery(1, 20))).Items);
        Assert.Equal((sent.Signatures[0].Id, sent.Id, "كتاب غرامة التأخير", "E-1", 0, false), (row.Id, row.DocumentId, row.DocumentKindName, row.ProjectCode, row.WaitingDays, row.IsClearance));
        await _w.Decide(row.Id, contracts);
        Assert.Empty(await Pending(contracts));
        Assert.Equal([$"رئيس الفرع: {sent.Number}"], await Pending(branchHead));
        await _w.SignAll(sent.Id);
        Assert.Empty(await Pending(branchHead));
    }

    [Fact]
    public async Task A_closed_project_stops_the_signatures()
    {
        var (letter, _) = await Penalty();
        var sent = await _w.Submit(letter.Document.Id);
        await _w.As(Head, new TerminateSupervisionContractCommand(sent.Contract!.Id, new SupervisionReasonDto { Reason = "خلاف مع المقاول" }));
        Assert.True((await _w.Header(sent.Id)).Signatures[0].CanDecide);   // غرامة عقد مفسوخ تبقى مستحقة
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(sent.ProjectId!.Value, new SupervisionProjectStatusFormDto { Status = 4, Reason = "أُلغي المشروع" }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Decide(sent.Signatures[0].Id, SignerOf(Role.Contracts)));
        Assert.All((await _w.Header(sent.Id)).Signatures, s => Assert.False(s.CanDecide));
        Assert.False((await _w.Header(sent.Id)).CanReturnToDraft);
    }

    [Fact]
    public async Task Paper_documents_are_not_sent_and_electronic_ones_are_not_edited_from_the_documents_page()
    {
        var (letter, _) = await Penalty();
        var project = letter.Document.ProjectId!.Value;
        var minutes = await _w.AddDocument(DocumentForm(project, SupervisionDocumentKind.MeetingMinutes));
        Assert.Equal((false, false), (minutes.IsElectronic, minutes.CanSubmit));
        Assert.Contains("بصورتها الموقّعة", await Refused<InvalidOperationException>(() => _w.Submit(minutes.Id)), StringComparison.Ordinal);
        Assert.Contains("من صفحته", await Refused<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionDocumentCommand(letter.Document.Id))), StringComparison.Ordinal);
        Assert.Equal(Status.Draft, (Status)(await _w.Header(letter.Document.Id)).Status);
    }
}
