using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Complaints.Commands.Create;
using Application.Features.EngineeringSupervision.Complaints.Commands.Decide;
using Application.Features.EngineeringSupervision.Complaints.Commands.Delete;
using Application.Features.EngineeringSupervision.Complaints.Commands.Update;
using Application.Features.EngineeringSupervision.Complaints.Queries.GetAll;
using Application.Features.EngineeringSupervision.Documents.Commands.Delete;
using Application.Features.EngineeringSupervision.Documents.Queries.GetAll;
using Application.Features.EngineeringSupervision.Documents.Queries.GetPrint;
using Application.Features.EngineeringSupervision.Settings.Commands.Update;
using Application.Features.EngineeringSupervision.Settings.Queries.Get;
using Application.Features.EngineeringSupervision.Tenders.Commands.Cancel;
using Application.Features.EngineeringSupervision.Tenders.Commands.Fail;
using Application.Features.EngineeringSupervision.Tenders.Commands.OpenFinancial;
using Application.Features.EngineeringSupervision.TenderSessions.Commands.Delete;
using Application.Features.EngineeringSupervision.TenderSessions.Commands.Update;
using Application.Features.EngineeringSupervision.TenderSessions.Queries.GetAll;
using Application.Features.EngineeringSupervision.TenderSessions.Queries.GetById;
using Application.Features.EngineeringSupervision.TenderSessions.Queries.GetCommittees;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Kind = Domain.Enums.EngineeringSupervision.SupervisionDocumentKind;
using Path = Domain.Enums.EngineeringSupervision.SupervisionTenderPath;
using Phase = Domain.Enums.EngineeringSupervision.SupervisionTenderPhase;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>لجنتا الفض ومحاضر جلساتهما: العضوية والمدة والتوقيع، وما ينقل العملية بين المغلفات والتراجع عنه، ومهلة الاعتراض والتظلمات</summary>
public sealed class SupervisionTenderSessionTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static async Task<string> Refused(Func<Task> run) => (await Assert.ThrowsAsync<InvalidOperationException>(run)).Message;

    /// <summary>عملية بعرضين وصلت إلى فتح الوثائق</summary>
    private async Task<(SupervisionTenderDto Tender, SupervisionBidDto A, SupervisionBidDto B)> Opened(Path path = Path.Public)
    {
        var tender = await _w.Announce(TenderForm((await _w.Open()).Id, path));
        var (a, b) = (await _w.AddBid(tender.Id, "النور"), await _w.AddBid(tender.Id, "الأمل"));
        return (await _w.StartOpening(tender.Id), a, b);
    }

    private async Task Objection(int days)
    {
        var settings = await _w.As(Head, new GetSupervisionSettingsQuery(null));
        settings.Contracting.ObjectionDays = days;
        await _w.As(Head, new UpdateSupervisionSettingsCommand(new SupervisionSettingsFormDto
        {
            Terms = settings.Terms, StaleProjectDays = settings.StaleProjectDays, VisitEntryDays = settings.VisitEntryDays,
            GuaranteeFirstAlertDays = settings.GuaranteeFirstAlertDays, GuaranteeSecondAlertDays = settings.GuaranteeSecondAlertDays, Contracting = settings.Contracting
        }));
    }

    [Fact]
    public async Task An_opening_committee_belongs_to_the_branch_and_works_for_a_term()
    {
        _w.AddSigners();
        var form = OpeningCommitteeForm(Kind.TechnicalOpeningCommittee, ChairedBy(Chair), With(Second), With(null, "م. زائر"),
            new SupervisionCommitteeMemberFormDto { UserId = Head, Role = (int)SupervisionCommitteeRole.Organizer });
        var draft = await _w.AddDocument(form);
        Assert.Equal((null, Branch, Day(-30).AddMonths(3)), (draft.ProjectId, draft.BranchId, draft.ValidUntil));   // من إعدادات الفرع
        Assert.Equal(4, draft.Members.Count);
        var order = await _w.Approve(draft.Id);
        Assert.Equal("مؤرشفة", order.StatusName);
        Assert.Equal([(int?)SupervisionSignerRole.BranchHead], order.Signatures.Where(s => s.Role != null).Select(s => s.Role));

        // حذف العضو المكرر ومن ليس من الفرع ومن بلا رئيس
        await Assert.ThrowsAnyAsync<Exception>(() => _w.AddDocument(OpeningCommitteeForm(Kind.FinancialOpeningCommittee, With(Second))));
        await Assert.ThrowsAnyAsync<Exception>(() => _w.AddDocument(OpeningCommitteeForm(Kind.FinancialOpeningCommittee, ChairedBy(Chair), With(Chair))));

        async Task<int> Count(SupervisionDocumentFilterDto filter, int user = Head) => (await _w.As(user, new GetSupervisionDocumentsQuery(filter))).TotalCount;
        Assert.Equal(1, await Count(new() { Kind = (int)Kind.TechnicalOpeningCommittee, ValidNow = true }));
        Assert.Equal(0, await Count(new() { Kind = (int)Kind.TechnicalOpeningCommittee }, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Header(order.Id, Stranger));
        var expired = OpeningCommitteeForm(Kind.FinancialOpeningCommittee);
        _w.AddUser(FinancialChair, Branch, "م. رئيس المالية", SupervisionPermissions.SignAsMember);
        _w.AddUser(FinancialSecond, Branch, "م. عضو المالية", SupervisionPermissions.SignAsMember);
        expired.ValidUntil = Day(-5);
        await _w.Approve((await _w.AddDocument(expired)).Id);
        Assert.Equal(1, await Count(new() { ValidNow = true }));

        // مرفقاتها في مجلد فرعها، وطباعتها بلا مشروع
        await _w.Scan(order.Id);
        Assert.StartsWith($"supervision/branches/{Branch}/", _w.Read(db => db.SupervisionAttachments.First(a => a.DocumentId == order.Id).StorageKey));
        var print = await _w.As(Head, new GetSupervisionDocumentPrintQuery(order.Id));
        Assert.Null(print.OwnerName);
        Assert.NotEmpty(print.BranchName);

        // الجلسة بلا لجنة سارية في يومها
        var (tender, a, b) = await Opened(Path.Direct);
        await _w.Price(a.Id, 100);
        await _w.Price(b.Id, 120);
        Assert.Contains("يسري يوم الجلسة", await Refused(() => _w.AddSession(SessionForm(tender.Id, a.Id))));
        Assert.Contains("بعد انتهاء مدة عمل", await Refused(async () =>
        {
            var session = SessionForm(tender.Id, a.Id);
            session.CommitteeDocumentId = _w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == Kind.FinancialOpeningCommittee).Id);
            await _w.AddSession(session);
        }));
    }

    [Fact]
    public async Task The_committees_of_the_current_opening_are_offered_with_the_one_in_term()
    {
        await _w.AddOpeningCommittees();
        var expired = OpeningCommitteeForm(Kind.TechnicalOpeningCommittee);
        expired.ValidUntil = Day(-5);
        var old = await _w.AddDocument(expired);
        Task<List<SupervisionDocumentPickDto>> Pick(int id, int user = Head) => _w.As(user, new GetSupervisionTenderSessionCommitteesQuery(id));

        var waiting = await _w.Announce(TenderForm((await _w.Open(ProjectForm("E-2"))).Id));
        Assert.Empty(await Pick(waiting.Id));   // لم يبدأ الفض

        var (tender, a, b) = await Opened();
        var items = await Pick(tender.Id);
        Assert.All(items, i => Assert.Equal((int)Kind.TechnicalOpeningCommittee, i.Kind));
        Assert.Equal((2, 1), (items.Count, items.Count(i => i.IsDefault)));
        Assert.Equal((false, Day(-5)), (items.Single(i => i.Id == old.Id).IsDefault, items.Single(i => i.Id == old.Id).ValidUntil));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Pick(tender.Id, Stranger));

        // بعد مغلف الوثائق: المالية
        await _w.Score(a.Id, Phase.Documents);
        await _w.Score(b.Id, Phase.Documents);
        await _w.HoldSession(tender.Id);
        items = await Pick(tender.Id);
        Assert.Equal(((int)Kind.FinancialOpeningCommittee, true), (items.Single().Kind, items.Single().IsDefault));
    }

    [Fact]
    public async Task Documents_minutes_need_every_offer_scored_and_every_signature_then_move_the_tender()
    {
        await _w.AddOpeningCommittees();
        var (tender, a, b) = await Opened();
        Assert.Equal((int?)Phase.Documents, tender.CanAddSession);
        await _w.Score(a.Id, Phase.Documents);

        var form = SessionForm(tender.Id);
        (form.NoKinship, form.ObserverName, form.HeldAt) = (false, "ممثل المالك", Day(-4));
        Assert.Contains("قبل نهاية التقديم", await Refused(() => _w.AddSession(form)));
        form.HeldAt = Day(-2).AddHours(9);
        form.Members = [new() { UserId = Chair, Role = (int)SupervisionCommitteeRole.Complementary }];
        Assert.Contains("المتمم مكتوب في قرار تشكيل اللجنة", await Refused(() => _w.AddSession(form)));
        form.Members = [new() { UserId = FinancialChair, Role = (int)SupervisionCommitteeRole.Complementary }];
        var session = await _w.AddSession(form);   // لم تُعقد جلسة مالية بعد: لا تعارض
        Assert.Matches("^[A-Z0-9_]+-[0-9]{2}-0001$", session.Document.Number);
        Assert.Equal(("الوثائق", 3, 2), (session.PhaseName.Trim(), session.Document.Members.Count, session.Bids.Count));
        Assert.Contains("محضر", await Refused(() => _w.AddSession(SessionForm(tender.Id))));   // واحد لكل مرحلة

        var id = session.Document.Id;
        Assert.Contains("عروض لم تُقيَّم: 1", await Refused(() => _w.Submit(id)));
        await _w.Score(b.Id, Phase.Documents, 0.9m);
        Assert.Contains("إقرار لم تقرّ به اللجنة", await Refused(() => _w.Submit(id)));
        (form.Summary, form.RowVersion) = ("قرابة لا تؤثر", null);
        await _w.As(Head, new UpdateSupervisionTenderSessionCommand(id, form));
        var sent = await _w.Submit(id);
        Assert.Equal([1, 1, 1, 2, 3], sent.Signatures.Select(s => s.Step).Order());   // اللجنة ومتممها، ثم العقود، ثم رئيس الفرع
        Assert.Equal(2, sent.Signatures.Select(s => s.Capacity).Where(c => c is "عضو متمم" or "رئيس اللجنة").Distinct().Count());
        // الأرقام مقفلة ما دام المحضر يُوقَّع
        Assert.Contains("محضر", await Refused(() => _w.Score(a.Id, Phase.Documents, 0.9m)));
        Assert.False((await _w.Bid(a.Id)).CanEvaluateDocuments);
        Assert.Contains("بانتظار التواقيع", await Refused(() => _w.As(Head, new FailSupervisionTenderCommand(tender.Id, new SupervisionTenderCloseDto { Reason = "سبب" }))));

        // رفض توقيع يعيده للتصحيح
        var waiting = Waiting(await _w.Header(id));
        await _w.Decide(waiting[0].Id, SignerOf(waiting[0]), SupervisionApprovalDecision.Rejected, "علامة خاطئة");
        Assert.Equal("مرفوضة", (await _w.Header(id)).StatusName);
        await _w.Score(b.Id, Phase.Documents, 0.5m);
        await _w.Approve(id);
        var moved = await _w.Tender(tender.Id);
        Assert.Equal(("فتح المالي والتنسيب", 1, (int?)Phase.Financial), (moved.StatusName, moved.ValidBidsCount, moved.CanAddSession));
        Assert.Equal("مستبعد", (await _w.Bid(b.Id)).StatusName);
        Assert.Contains(_w.NotesOf(Follower).Concat(_w.NotesOf(SignerOf(SupervisionSignerRole.BranchHead))).Concat(_w.NotesOf(Head)),
            n => n.Type == NotificationType.SupervisionTenderStep);

        // قرار اللجنة لا يُعاد مسودة وعليه محضر، والمحضر يُعاد ما لم تُدخل الأسعار
        var committee = _w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == Kind.TechnicalOpeningCommittee).Id);
        Assert.Contains(session.Document.Number, await Refused(() => _w.ToDraft(committee)));
        await _w.ToDraft(id);
        Assert.Equal("فتح الوثائق والتأهيل", (await _w.Tender(tender.Id)).StatusName);
        await _w.Approve(id);
        await _w.Price(a.Id, 500);
        Assert.Contains("أُدخلت أسعار العروض", await Refused(() => _w.ToDraft(id)));

        // المتمم صوّت في الفنية: لا تُعقد المالية وهو رئيسها
        Assert.Contains("لا تُجمع العضويتان", await Refused(() => _w.AddSession(SessionForm(tender.Id, a.Id))));
        Assert.Equal(1, (await _w.As(Head, new GetSupervisionTenderSessionsQuery(new SupervisionDocumentFilterDto { TenderId = tender.Id }))).TotalCount);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionTenderSessionByIdQuery(id)));
    }

    [Fact]
    public async Task A_technical_result_opens_an_objection_period_and_complaints_hold_the_financial_envelopes()
    {
        await _w.AddOpeningCommittees();
        await Objection(4);
        var (tender, a, b) = await Opened(Path.MultiStage);
        await _w.Score(a.Id, Phase.Documents);
        await _w.Score(b.Id, Phase.Documents);
        Assert.Contains("بعد", (await Refused(() => _w.Score(a.Id, Phase.Technical))) + " بعد");
        Assert.Equal("التقييم الفني", (await _w.HoldSession(tender.Id)).StatusName);
        await _w.Score(a.Id, Phase.Technical, 0.9m);
        Assert.Equal((60m, "راسب فنياً"), ((await _w.Score(b.Id, Phase.Technical, 0.6m)).TechnicalScore, (await _w.Bid(b.Id)).StatusName));
        var held = await _w.HoldSession(tender.Id);
        Assert.Equal(("مهلة الاعتراض", Day(4), null), (held.StatusName, held.ObjectionEndsOn, held.CanAddSession));

        // التظلم: ممن قدّم عرضاً، ويُبتّ فيه بسبب
        SupervisionComplaintFormDto Form(int contractorId, DateTime? at = null) => new() { TenderId = tender.Id, ContractorId = contractorId, FiledAt = at ?? Day(0), Text = " علامتي أقل مما أستحق " };
        _w.AddUser(25, Branch, "باتّ في التظلمات", SupervisionPermissions.DecideComplaint);
        Assert.Contains("يتظلم من قدّم فيها عرضاً", await Refused(async () => await _w.As(Head, new CreateSupervisionComplaintCommand(Form((await _w.AddContractor("غريب")).Id)))));
        Assert.Contains("قبل بداية التقديم", await Refused(() => _w.As(Head, new CreateSupervisionComplaintCommand(Form(b.ContractorId, Day(-25))))));
        var complaint = await _w.As(Head, new CreateSupervisionComplaintCommand(Form(b.ContractorId)));
        Assert.Equal(("علامتي أقل مما أستحق", true, true), (complaint.Text, complaint.CanEdit, complaint.CanDecide));
        Assert.Contains(_w.NotesOf(25), n => n.Title == "تظلم في عملية تعاقد");
        Assert.Equal(1, (await _w.Tender(tender.Id)).PendingComplaintsCount);

        Task<SupervisionTenderDto> Open() => _w.As(Head, new OpenSupervisionTenderFinancialCommand(tender.Id, new SupervisionStepDto()));
        Assert.Contains("مهلة الاعتراض حتى نهاية", await Refused(Open));
        _w.Change(db => db.SupervisionTenders.Single(t => t.Id == tender.Id).ObjectionEndsOn = Day(-1));
        Assert.Contains("تظلمات لم يُبتّ فيها: 1", await Refused(Open));
        Task<SupervisionComplaintDto> Decide(SupervisionComplaintDecision decision, DateTime? at = null, string? note = "راجعنا البطاقة") =>
            _w.As(Head, new DecideSupervisionComplaintCommand(complaint.Id, new SupervisionComplaintDecisionDto { Decision = (int)decision, DecidedAt = at ?? Day(0), Note = note }));
        await Assert.ThrowsAsync<ValidationException>(() => Decide(SupervisionComplaintDecision.Rejected, note: " "));
        Assert.Contains("قبل تاريخ التظلم", await Refused(() => Decide(SupervisionComplaintDecision.Rejected, Day(-1))));
        Assert.Contains("لم يُبتّ في التظلم بعد", await Refused(() => Decide(SupervisionComplaintDecision.Pending)));
        await _w.As(Head, new UpdateSupervisionComplaintCommand(complaint.Id, Form(b.ContractorId)));
        Assert.Equal((false, (int)SupervisionComplaintDecision.Rejected), ((await Decide(SupervisionComplaintDecision.Rejected)).CanEdit, _w.Read(db => (int)db.SupervisionComplaints.Single().Decision)));
        Assert.Contains("يُتراجع عن القرار أولاً", await Refused(() => _w.As(Head, new DeleteSupervisionComplaintCommand(complaint.Id))));
        await Decide(SupervisionComplaintDecision.Pending);
        await Decide(SupervisionComplaintDecision.Accepted);
        Assert.Equal(0, (await _w.As(Stranger, new GetSupervisionComplaintsQuery(new SupervisionComplaintFilterDto()))).TotalCount);
        Assert.Equal(1, (await _w.As(Head, new GetSupervisionComplaintsQuery(new SupervisionComplaintFilterDto { TenderId = tender.Id, Decision = 2 }))).TotalCount);

        // قُبل التظلم: يُعاد المحضر الفني ويُصحَّح، ثم يُفتح المالي
        var technical = (await _w.Tender(tender.Id)).Papers.Single(p => p.Phase == (int)Phase.Technical).DocumentId;
        await _w.ToDraft(technical);
        Assert.Equal(("التقييم الفني", (DateTime?)null), ((await _w.Tender(tender.Id)).StatusName, (await _w.Tender(tender.Id)).ObjectionEndsOn));
        await _w.Score(b.Id, Phase.Technical, 0.8m);
        await _w.Approve(technical);
        _w.Change(db => db.SupervisionTenders.Single(t => t.Id == tender.Id).ObjectionEndsOn = Day(-1));
        Assert.True((await _w.Tender(tender.Id)).CanOpenFinancial);
        Assert.Equal("فتح المالي والتنسيب", (await Open()).StatusName);

        // 90 × 60% + 90 × 40% = 90، و80 × 60% + 100 × 40% = 88
        await _w.Price(a.Id, 1_000);
        await _w.Price(b.Id, 900);
        Assert.Equal((1, 90m, 2, 88m), ((await _w.Bid(a.Id)).Rank, (await _w.Bid(a.Id)).FinalPercent, (await _w.Bid(b.Id)).Rank, (await _w.Bid(b.Id)).FinalPercent));
        Assert.Contains("بعد معرفتها", await Refused(() => _w.ToDraft(technical)));
    }

    [Fact]
    public async Task Financial_minutes_recommend_a_priced_offer_or_explain_a_failure()
    {
        await _w.AddOpeningCommittees();
        var (tender, cheap, dear) = await _w.Priced(TenderForm((await _w.Open()).Id));
        await _w.Price(dear.Id, null);
        Assert.Contains("لم يُدخل سعره", await Refused(() => _w.AddSession(SessionForm(tender.Id, dear.Id))));
        var form = SessionForm(tender.Id);
        var session = await _w.AddSession(form);
        var id = session.Document.Id;
        Assert.Contains("عروض لم تُدخل أسعارها: 1", await Refused(() => _w.Submit(id)));
        await _w.Price(dear.Id, 9_500);
        Assert.Contains("اختر العرض الموصى بالترسية عليه", await Refused(() => _w.Submit(id)));
        (form.RecommendedBidId, form.IsUnanimous) = (dear.Id, null);
        var edited = await _w.As(Head, new UpdateSupervisionTenderSessionCommand(id, form));
        Assert.Contains(edited.Document.Warnings, x => x.Contains("ليس الأول: رتبته 2 من 2"));
        Assert.Contains("بالإجماع أم بالأغلبية", await Refused(() => _w.Submit(id)));

        // بلا توصية: يكفي ملخص يوصي بالفشل
        (form.RecommendedBidId, form.Summary) = (null, "الأسعار فوق التقدير — توصي اللجنة بإعلان الفشل");
        await _w.As(Head, new UpdateSupervisionTenderSessionCommand(id, form));
        _w.AddUser(26, Branch, "مغلق العمليات", SupervisionPermissions.CloseTender);
        await _w.Approve(id);
        Assert.Contains(_w.NotesOf(26), n => n.Title.Contains("توصي بإعلان فشل"));
        Assert.Contains("أوصى المحضر بإعلان الفشل", await Refused(() => _w.AddAward(AwardForm(tender.Id))));
        await _w.As(Head, new FailSupervisionTenderCommand(tender.Id, new SupervisionTenderCloseDto { Reason = "الأسعار فوق التقدير" }));
        Assert.Contains("لا يُتراجع عن الوثيقة", await Refused(() => _w.ToDraft(id)));
    }

    [Fact]
    public async Task Financial_declarations_are_kept_as_answered_and_a_refused_one_is_explained()
    {
        await _w.AddOpeningCommittees();
        var (tender, cheap, _) = await _w.Priced(TenderForm((await _w.Open()).Id));
        var form = SessionForm(tender.Id, cheap.Id);
        var id = (await _w.AddSession(form)).Document.Id;
        async Task<(bool?, bool?)> Save(bool? opened, bool? verified, string? summary = null)
        {
            (form.OpenedInOrder, form.PricesVerified, form.Summary) = (opened, verified, summary);
            var saved = await _w.As(Head, new UpdateSupervisionTenderSessionCommand(id, form));
            return (saved.OpenedInOrder, saved.PricesVerified);
        }

        // لم تُسأل اللجنة: يبقيان فارغين ولا يمنعان الإرسال
        var read = await _w.As(Head, new GetSupervisionTenderSessionByIdQuery(id));
        Assert.Equal(((bool?)null, (bool?)null), (read.OpenedInOrder, read.PricesVerified));
        await _w.Submit(id);
        await _w.ToDraft(id);

        // امتنعت عن أحدهما: يُشرح في الملخص
        Assert.Equal((false, true), await Save(false, true));
        Assert.Contains("إقرار لم تقرّ به اللجنة", await Refused(() => _w.Submit(id)));
        Assert.Equal((null, false), await Save(null, false));
        Assert.Contains("إقرار لم تقرّ به اللجنة", await Refused(() => _w.Submit(id)));
        Assert.Equal((true, false), await Save(true, false, "خطأ جمع في جدول أحد العروض، صُحّح أمام اللجنة"));
        await _w.Submit(id);
        await _w.ToDraft(id);

        Assert.Equal((true, true), await Save(true, true));
        var log = _w.Read(db => db.SupervisionActivityLogs.Where(l => l.Details != null).OrderByDescending(l => l.Id).Select(l => l.Details!).First());
        Assert.Contains("تحققت اللجنة من الحسابات: لا ← نعم", log);
        Assert.DoesNotContain("فُضّت العروض بالتسلسل", log);   // لم يتغيّر
        await _w.Approve(id);
        read = await _w.As(Head, new GetSupervisionTenderSessionByIdQuery(id));
        Assert.Equal(((bool?)true, (bool?)true, "مؤرشفة"), (read.OpenedInOrder, read.PricesVerified, read.Document.StatusName));
    }

    [Fact]
    public async Task Declarations_of_the_financial_opening_are_ignored_in_other_sessions()
    {
        await _w.AddOpeningCommittees();
        var (tender, a, b) = await Opened();
        await _w.Score(a.Id, Phase.Documents);
        await _w.Score(b.Id, Phase.Documents);
        var form = SessionForm(tender.Id);
        (form.OpenedInOrder, form.PricesVerified) = (false, true);
        var session = await _w.AddSession(form);
        Assert.Equal(((bool?)null, (bool?)null), (session.OpenedInOrder, session.PricesVerified));
        var edited = await _w.As(Head, new UpdateSupervisionTenderSessionCommand(session.Document.Id, form));
        Assert.Equal(((bool?)null, (bool?)null), (edited.OpenedInOrder, edited.PricesVerified));
        await _w.Submit(session.Document.Id);   // ولا يلزم لهما ملخص
    }

    [Fact]
    public async Task Draft_minutes_are_removed_and_closing_a_tender_waits_for_nothing_but_signatures()
    {
        await _w.AddOpeningCommittees();
        var (tender, a, b) = await Opened();
        await _w.Score(a.Id, Phase.Documents);
        await _w.Score(b.Id, Phase.Documents);
        var session = await _w.AddSession(SessionForm(tender.Id));
        await _w.As(Head, new DeleteSupervisionTenderSessionCommand(session.Document.Id));
        Assert.Equal(0, _w.Read(db => db.SupervisionTenderSessions.Count()));
        session = await _w.AddSession(SessionForm(tender.Id));
        var cancelled = await _w.As(Head, new CancelSupervisionTenderCommand(tender.Id, new SupervisionTenderCloseDto { Reason = "أُوقف التمويل" }));
        Assert.Equal((false, null), (cancelled.CanCancel, cancelled.CanAddSession));
        // المسودة التي بقيت لا تُرسل، وتُحذف
        Assert.Contains("ملغاة", await Refused(() => _w.Submit(session.Document.Id)));
        await _w.As(Head, new DeleteSupervisionTenderSessionCommand(session.Document.Id));
        await Assert.ThrowsAnyAsync<Exception>(() => _w.As(Head, new DeleteSupervisionDocumentCommand(_w.Read(db => db.SupervisionDocuments.First(d => d.Kind == Kind.TechnicalOpeningCommittee).Id))));
    }
}
