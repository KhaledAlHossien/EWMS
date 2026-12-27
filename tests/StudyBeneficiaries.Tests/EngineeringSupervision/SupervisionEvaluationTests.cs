using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contractors.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetAll;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetById;
using Application.Features.EngineeringSupervision.Evaluations;
using Application.Features.EngineeringSupervision.Evaluations.Commands.Create;
using Application.Features.EngineeringSupervision.Evaluations.Commands.Delete;
using Application.Features.EngineeringSupervision.Evaluations.Commands.Update;
using Application.Features.EngineeringSupervision.Evaluations.Queries.GetAll;
using Application.Features.EngineeringSupervision.Evaluations.Queries.GetById;
using Application.Features.EngineeringSupervision.Evaluations.Queries.GetCriteria;
using Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Create;
using Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Update;
using Application.Features.EngineeringSupervision.InvestmentHandovers.Queries.GetAll;
using Application.Features.EngineeringSupervision.InvestmentHandovers.Queries.GetById;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Kind = Domain.Enums.EngineeringSupervision.SupervisionDocumentKind;
using Recommendation = Domain.Enums.EngineeringSupervision.SupervisionEvaluationRecommendation;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>بطاقة تقييم المقاول وما تجمعه في سجله، ومحضر التسليم للاستثمار</summary>
public sealed class SupervisionEvaluationTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionEvaluationTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    private async Task Refused<TException>(string message, Func<Task> run) where TException : Exception =>
        Assert.Contains(message, (await Assert.ThrowsAsync<TException>(run)).Message, StringComparison.Ordinal);

    private async Task<List<int>> Criteria() => (await _w.As(Head, new GetSupervisionEvaluationCriteriaQuery())).SelectMany(a => a.Criteria).Select(c => c.Id).ToList();

    /// <summary>علامة واحدة لكل البنود</summary>
    private async Task<SupervisionEvaluationFormDto> Form(int contractId, int score = 4, Recommendation recommendation = Recommendation.Continue, DateTime? date = null) => new()
    {
        ContractId = contractId,
        DocumentDate = date ?? DateTime.Today,
        SiteEngineerName = " مهندس الموقع ",
        Recommendation = (int)recommendation,
        Scores = (await Criteria()).Select(id => new SupervisionEvaluationScoreFormDto { CriterionId = id, Score = score }).ToList()
    };

    private Task<SupervisionEvaluationDto> Add(SupervisionEvaluationFormDto form, int user = Head) => _w.As(user, new CreateSupervisionEvaluationCommand(form));

    private Task<SupervisionEvaluationDto> Get(int id, int user = Head) => _w.As(user, new GetSupervisionEvaluationByIdQuery(id));

    private async Task<SupervisionContractorRatingDto?> Rating(int contractorId, int user = Head) =>
        (await _w.As(user, new GetSupervisionContractorByIdQuery(contractorId))).Rating;

    // ════════════════════ البطاقة ════════════════════

    [Theory]
    [InlineData(145, 29, 100, SupervisionEvaluationGrade.Excellent)]
    [InlineData(131, 29, 90.34, SupervisionEvaluationGrade.Excellent)]
    [InlineData(130, 29, 89.66, SupervisionEvaluationGrade.VeryGood)]
    [InlineData(116, 29, 80, SupervisionEvaluationGrade.VeryGood)]
    [InlineData(102, 29, 70.34, SupervisionEvaluationGrade.Good)]
    [InlineData(87, 29, 60, SupervisionEvaluationGrade.Acceptable)]
    [InlineData(86, 29, 59.31, SupervisionEvaluationGrade.Weak)]
    [InlineData(29, 29, 20, SupervisionEvaluationGrade.Weak)]
    public void The_grade_follows_the_percent(int total, int criteria, double percent, SupervisionEvaluationGrade grade)
    {
        Assert.Equal((decimal)percent, SupervisionEvaluationRules.Percent(total, criteria));
        Assert.Equal(grade, SupervisionEvaluationRules.Grade((decimal)percent));
    }

    [Fact]
    public async Task The_card_has_the_axes_of_the_guide()
    {
        var axes = await _w.As(Head, new GetSupervisionEvaluationCriteriaQuery());
        Assert.Equal(Enumerable.Range(1, 10), axes.Select(a => a.Number));
        Assert.Equal(29, axes.Sum(a => a.Criteria.Count));
        Assert.All(axes, a => Assert.Equal((a.Criteria.Count * 5, 0), (a.MaxTotal, a.Total)));
        Assert.All(axes.SelectMany(a => a.Criteria), c => Assert.True(!string.IsNullOrWhiteSpace(c.Text) && c.Score == null));
    }

    [Fact]
    public async Task A_card_is_graded_when_every_criterion_has_its_score()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id, 40);
        var form = await Form(contract.Id);
        var missing = form.Scores![^1];
        form.Scores.RemoveAt(form.Scores.Count - 1);
        var card = await Add(form);
        Assert.Matches(@"^EV-\d\d-0001$", card.Document.Number);
        Assert.Equal((29, 28, 112, null, null, "مهندس الموقع"), (card.CriteriaCount, card.ScoredCount, card.Total, card.Percent, card.GradeName, card.SiteEngineerName));
        Assert.Equal((false, "بنود في البطاقة لم تُقيَّم: 1"), (card.Document.CanSubmit, card.Document.SubmitBlockedReason));
        await Refused<InvalidOperationException>("لم تُقيَّم: 1", () => _w.Submit(card.Document.Id));

        missing.Score = 2;
        form.Scores.Add(missing);
        var full = await _w.As(Head, new UpdateSupervisionEvaluationCommand(card.Document.Id, form));
        Assert.Equal((114, 145, 78.62m, "جيد"), (full.Total, full.MaxTotal, full.Percent, full.GradeName));
        Assert.Equal(full.Total, full.Axes.Sum(a => a.Total));
        Assert.Contains("علامات البنود", _w.LogOf(SupervisionEntityType.Document, card.Document.Id).Last().Details, StringComparison.Ordinal);

        // توقيع رئيس الفرع وحده
        var sent = await _w.Submit(card.Document.Id);
        Assert.Equal("رئيس الفرع", Assert.Single(sent.Signatures).Capacity);
        Assert.Null(await Rating(contract.ContractorId));   // لم تُعتمد بعد
        await _w.SignAll(card.Document.Id);
        // بند أُضيف إلى البطاقة بعد اعتمادها لا ينقصها
        _w.Change(db => db.SupervisionEvaluationCriteria.Add(new() { AxisNumber = 10, AxisTitle = "آخر", Text = "بند جديد", SortOrder = 99, IsActive = true }));
        var archived = await Get(card.Document.Id);
        Assert.Equal((29, 78.62m, 29), (archived.CriteriaCount, archived.Percent, archived.Axes.Sum(a => a.Criteria.Count)));
        Assert.Equal(30, (await Criteria()).Count);
    }

    [Fact]
    public async Task Bad_scores_are_refused()
    {
        var contract = await _w.AddRunning((await _w.Open()).Id, 40);
        async Task Bad<TException>(string message, Action<SupervisionEvaluationFormDto> change) where TException : Exception
        {
            var form = await Form(contract.Id);
            change(form);
            await Refused<TException>(message, () => Add(form));
        }
        await Bad<ValidationException>("العلامة من 1 إلى 5", f => f.Scores![3].Score = 6);
        await Bad<ValidationException>("العلامة من 1 إلى 5", f => f.Scores![3].Score = 0);
        await Bad<ValidationException>("التوصية", f => f.Recommendation = 9);
        await Bad<InvalidOperationException>("بند مكرر في التقييم", f => f.Scores!.Add(f.Scores[0]));
        await Bad<KeyNotFoundException>("بند غير موجود في بطاقة التقييم", f => f.Scores![0].CriterionId = 999);
        var waiting = await _w.AddCertified(contract.ProjectId);
        await Bad<InvalidOperationException>("لم تُسجَّل مباشرة هذا العقد", f => f.ContractId = waiting.Id);
        Assert.Equal(0, _w.Read(db => db.SupervisionEvaluations.Count()));
    }

    [Fact]
    public async Task The_register_of_contractors_gathers_the_approved_cards()
    {
        _w.AddUser(20, Branch, "سجل المقاولين", SupervisionPermissions.ViewContractors, SupervisionPermissions.ChangeContractorStatus, SupervisionPermissions.ViewEvaluations);
        _w.AddUser(21, Branch, "بلا تقييمات", SupervisionPermissions.ViewContractors);
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 40);
        var contractor = contract.ContractorId;
        Assert.Null(await Rating(contractor));

        // أُدخلت الأحدث تاريخاً أولاً: الأخيرة بتاريخها لا بإدخالها
        var stop = await Add(await Form(contract.Id, 2, Recommendation.StopContracting, Day(-1)));
        await _w.SignAll((await _w.Submit(stop.Document.Id)).Id);
        var older = await Add(await Form(contract.Id, 5, date: Day(-20)));
        Assert.Contains($"للعقد بطاقة تقييم أخرى: {stop.Document.Number} (مؤرشفة)", older.Document.Warnings);
        await _w.SignAll((await _w.Submit(older.Document.Id)).Id);
        await Add(await Form(contract.Id, 1));   // مسودة لا تدخل

        var rating = (await Rating(contractor))!;
        Assert.Equal((2, 70m, "جيد", Day(-1), 40m, "ضعيف", "إيقاف التعاقد مستقبلاً"), (rating.Count, rating.AveragePercent, rating.AverageGradeName, rating.LastDate, rating.LastPercent, rating.LastGradeName, rating.LastRecommendationName));
        // السجل مشترك بين الفروع، وتقييمه لمن يعرض التقييمات
        Assert.Equal(70m, (await Rating(contractor, Stranger))!.AveragePercent);
        Assert.Null(await Rating(contractor, 21));
        Assert.Equal(70m, Assert.Single((await _w.As(20, new GetSupervisionContractorsQuery(new SupervisionContractorFilterDto()))).Items, c => c.Id == contractor).Rating!.AveragePercent);

        // توصية بإيقاف التعاقد تُخبر من يغيّر حالته، ولا تغيّرها هي
        var note = _w.NotesOf(20).Single(n => n.Type == NotificationType.SupervisionNextStep);
        Assert.Equal("تقييم يوصي بإيقاف التعاقد مع مقاول", note.Title);
        Assert.Equal("نشط", (await _w.As(Head, new GetSupervisionContractorByIdQuery(contractor))).StatusName);
        Assert.NotNull((await _w.As(20, new ChangeSupervisionContractorStatusCommand(contractor, new SupervisionContractorStatusFormDto { Status = 2, Reason = "بتوصية التقييم" }))).Rating);
    }

    [Fact]
    public async Task Cards_have_their_own_permissions()
    {
        _w.AddUser(20, Branch, "بلا تقييم", SupervisionPermissions.ViewDocuments);
        var contract = await _w.AddRunning((await _w.Open()).Id, 40);
        var card = await Add(await Form(contract.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(card.Document.Id, 20));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(card.Document.Id, Stranger));
        var form = await Form(contract.Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Add(form, Stranger));
        Assert.Equal((card.Document.Id, 80m, false), Assert.Single((await _w.As(Follower, new GetSupervisionEvaluationsQuery(new SupervisionDocumentFilterDto()))).Items) is var one ? (one.Document.Id, one.Percent!.Value, one.Document.CanEdit) : default);
        await _w.As(Head, new DeleteSupervisionEvaluationCommand(card.Document.Id));
        Assert.Equal(0, _w.Read(db => db.SupervisionEvaluationScores.Count()));
    }

    // ════════════════════ التسليم للاستثمار ════════════════════

    [Fact]
    public async Task What_is_handed_for_use_is_archived_with_its_paper()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 40);
        var form = new SupervisionInvestmentHandoverFormDto { ContractId = contract.Id, DocumentDate = Day(-1), Works = " الكتلة الأولى\nالسور ", IsFinal = true, DelivererName = "مندوب الإشراف" };
        await Refused<ValidationException>("اكتب الأعمال المسلَّمة", () => _w.As(Head, new CreateSupervisionInvestmentHandoverCommand(new() { ContractId = contract.Id, DocumentDate = Day(-1), Works = " " })));
        var report = await _w.As(Head, new CreateSupervisionInvestmentHandoverCommand(form));
        Assert.Matches(@"^PC05-\d\d-0001$", report.Document.Number);
        Assert.Equal(("الكتلة الأولى\nالسور", true), (report.Works, report.IsFinal));
        Assert.Equal(["تسليم نهائي للاستثمار قبل الاستلام المؤقت للعقد", "لم يُكتب اسم المسلّم أو المستلم — يوقّعان المحضر على الورق"], report.Document.Warnings);

        (form.IsFinal, form.ReceiverName, form.ReceiverTitle) = (false, "مدير المدرسة", "الجهة المستفيدة");
        var updated = await _w.As(Head, new UpdateSupervisionInvestmentHandoverCommand(report.Document.Id, form));
        Assert.Empty(updated.Document.Warnings);
        Assert.Contains("مدير المدرسة", _w.LogOf(SupervisionEntityType.Document, report.Document.Id).Last().Details, StringComparison.Ordinal);

        // يوقّعه رئيس الفرع في النظام والطرفان على الورق
        var sent = await _w.Submit(report.Document.Id);
        var signed = await _w.Decide(Assert.Single(sent.Signatures).Id, SignerOf(SupervisionSignerRole.BranchHead));
        Assert.Equal(("بانتظار التواقيع", true, 1), (signed.StatusName, signed.NeedsScan, signed.SignedCount));
        Assert.Equal("مؤرشفة", (await _w.Archive(report.Document.Id)).StatusName);
        Assert.Equal(SupervisionContractStatus.Running, (SupervisionContractStatus)(await _w.Contract(contract.Id)).Status);   // لا أثر له على العقد
        Assert.Equal(report.Document.Id, Assert.Single((await _w.As(Follower, new GetSupervisionInvestmentHandoversQuery(new SupervisionDocumentFilterDto()))).Items).Document.Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionInvestmentHandoverByIdQuery(report.Document.Id)));
    }

    // ════════════════════ قرارات اللجان ════════════════════

    [Fact]
    public async Task A_committee_has_one_chairman_and_known_members()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 80, 20);
        async Task Bad<TException>(string message, params SupervisionCommitteeMemberFormDto[] members) where TException : Exception =>
            await Refused<TException>(message, () => _w.AddDocument(CommitteeForm(project.Id, contract.Id, Kind.ProvisionalCommittee, members)));
        await Bad<InvalidOperationException>("للجنة رئيس واحد", ChairedBy(Chair), ChairedBy(Second));
        await Bad<InvalidOperationException>("أضف أعضاء اللجنة وحدّد رئيسها", With(Chair), With(Second));
        await Bad<InvalidOperationException>("موظف مكرر", ChairedBy(Chair), With(Chair));
        await Bad<ValidationException>("العضو 2", ChairedBy(Chair), new SupervisionCommitteeMemberFormDto { Role = 2 });
        await Bad<InvalidOperationException>("ليس من موظفي فرع الإشراف", ChairedBy(Chair), With(Stranger));

        // عضو من خارج النظام باسمه، ويُعرض من يوقّع في النظام
        var order = await _w.AddDocument(CommitteeForm(project.Id, contract.Id, Kind.ProvisionalCommittee, ChairedBy(Chair), With(Follower), With(null, "مندوب البلدية")));
        Assert.Equal([(true, "رئيس اللجنة"), (false, "عضو"), (false, "عضو")], order.Members.Select(m => (m.SignsElectronically!.Value, m.RoleName)));
        Assert.Equal("مندوب البلدية", order.Members[2].Name);
        // يوقّع القرارَ رئيسُ الفرع لا أعضاؤه
        Assert.Equal("رئيس الفرع", Assert.Single((await _w.Submit(order.Id)).Signatures).Capacity);
    }
}
