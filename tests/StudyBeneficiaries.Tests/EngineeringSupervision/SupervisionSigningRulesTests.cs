using Application.Common;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Approvals;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Xunit;
using Kind = Domain.Enums.EngineeringSupervision.SupervisionDocumentKind;
using Role = Domain.Enums.EngineeringSupervision.SupervisionSignerRole;
using Status = Domain.Enums.EngineeringSupervision.SupervisionContractStatus;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>قواعد التوقيع ودورة الوثيقة الإلكترونية وحدها، بلا قاعدة بيانات</summary>
public class SupervisionSigningRulesTests
{
    private static readonly DateTime Start = new(2026, 1, 1), End = new(2026, 6, 1);

    private static string Steps(Kind kind) => string.Join(" ← ", SupervisionSigningRules.StepsOf(kind)
        .Select(s => s.Members ? "اللجنة" : string.Join("، ", s.Roles.Select(SupervisionRules.Name))));

    // كما في نماذجهم: خانات التواقيع بترتيبها
    [Theory]
    [InlineData(Kind.ProvisionalCommittee, "رئيس الفرع")]
    [InlineData(Kind.FinalCommittee, "رئيس الفرع")]
    [InlineData(Kind.QualityReport, "اللجنة ← رئيس الفرع")]
    [InlineData(Kind.QuantitySurvey, "اللجنة ← المساحة والكميات ← رئيس الفرع")]
    [InlineData(Kind.PriceMatch, "التسعير والمقاييس ← رئيس الفرع")]
    [InlineData(Kind.MaterialMatch, "التسعير والمقاييس ← رئيس الفرع")]
    [InlineData(Kind.ProvisionalAcceptance, "اللجنة ← ضبط الجودة، المساحة والكميات، التسعير والمقاييس، المستودعات، المالية، العقود، إدارة المشاريع ← رئيس الفرع")]
    [InlineData(Kind.FinalAcceptance, "اللجنة")]
    [InlineData(Kind.InvestmentHandover, "رئيس الفرع")]
    [InlineData(Kind.PenaltyLetter, "العقود ← رئيس الفرع")]
    [InlineData(Kind.ContractorEvaluation, "رئيس الفرع")]
    [InlineData(Kind.FieldVisit, "")]
    [InlineData(Kind.EndOfWorks, "")]
    public void Each_document_is_signed_as_on_its_paper(Kind kind, string steps)
    {
        Assert.Equal(steps, Steps(kind));
        Assert.Equal(steps.Length > 0, SupervisionSigningRules.IsElectronic(kind));
    }

    [Fact]
    public void Each_capacity_has_one_permission_of_its_own()
    {
        var permissions = Enum.GetValues<Role>().Select(SupervisionSigningRules.PermissionOf).ToList();
        Assert.Equal(permissions.Count, permissions.Distinct().Count());
        Assert.All(permissions, p => Assert.Contains(AppPermissions.All, a => a.Name == p));
        Assert.Equal([.. permissions.Append(SupervisionPermissions.SignAsMember).Order()], AppPermissions.AnyOf["AnySupervisionSign"].Order());
        // المخالصات في محضر الاستلام المؤقت وحده، ورئيس الفرع ليس منها
        Assert.True(SupervisionSigningRules.IsClearance(Kind.ProvisionalAcceptance, Role.Finance));
        Assert.False(SupervisionSigningRules.IsClearance(Kind.ProvisionalAcceptance, Role.BranchHead));
        Assert.False(SupervisionSigningRules.IsClearance(Kind.ProvisionalAcceptance, null));
        Assert.False(SupervisionSigningRules.IsClearance(Kind.PenaltyLetter, Role.Contracts));
    }

    [Fact]
    public void A_step_whose_members_all_sign_on_paper_is_folded()
    {
        SupervisionCommitteeMember[] members =
        [
            new() { UserId = 7, Role = SupervisionCommitteeRole.Chairman }, new() { UserId = 8, Role = SupervisionCommitteeRole.Member }
        ];
        var rows = SupervisionSigningRules.RowsFor(Kind.QuantitySurvey, members);
        Assert.Equal([(1, (int?)7, "رئيس اللجنة", null), (1, 8, "عضو اللجنة", null), (2, null, null, Role.SurveyAndQuantities), (3, null, null, (Role?)Role.BranchHead)],
            rows.Select(r => (r.SortOrder, r.UserId, r.Title, r.Role)));
        Assert.All(rows, r => Assert.Equal(SupervisionApprovalDecision.Pending, r.Decision));

        Assert.Equal([(1, Role.SurveyAndQuantities), (2, Role.BranchHead)], SupervisionSigningRules.RowsFor(Kind.QuantitySurvey, []).Select(r => (r.SortOrder, r.Role!.Value)));
        Assert.Empty(SupervisionSigningRules.RowsFor(Kind.FinalAcceptance, []));

        // دور الخطوة التالية بعد اكتمال ما قبلها كلها
        Assert.Equal(1, SupervisionSigningRules.CurrentStep(rows));
        rows[0].Decision = SupervisionApprovalDecision.Approved;
        Assert.Equal(1, SupervisionSigningRules.CurrentStep(rows));
        rows[1].Decision = SupervisionApprovalDecision.ApprovedWithNotes;
        Assert.Equal(2, SupervisionSigningRules.CurrentStep(rows));
        rows.ForEach(r => r.Decision = SupervisionApprovalDecision.Approved);
        Assert.Null(SupervisionSigningRules.CurrentStep(rows));
    }

    // متى يُعدّ كل نوع: لا لجنة استلام قبل انتهاء الأعمال، ولا نهائي قبل المؤقت، وتصفية المفسوخ بحصره ومطابقته وغرامته
    [Theory]
    [InlineData(Kind.ProvisionalCommittee, Status.WorksEnded)]
    [InlineData(Kind.ProvisionalAcceptance, Status.WorksEnded)]
    [InlineData(Kind.QualityReport, Status.WorksEnded, Status.ProvisionallyAccepted, Status.Terminated)]
    [InlineData(Kind.QuantitySurvey, Status.WorksEnded, Status.ProvisionallyAccepted, Status.Terminated)]
    [InlineData(Kind.PriceMatch, Status.WorksEnded, Status.ProvisionallyAccepted, Status.Terminated)]
    [InlineData(Kind.MaterialMatch, Status.WorksEnded, Status.ProvisionallyAccepted, Status.Terminated)]
    [InlineData(Kind.PenaltyLetter, Status.WorksEnded, Status.ProvisionallyAccepted, Status.Terminated)]
    [InlineData(Kind.FinalCommittee, Status.ProvisionallyAccepted)]
    [InlineData(Kind.FinalAcceptance, Status.ProvisionallyAccepted)]
    [InlineData(Kind.InvestmentHandover, Status.Running, Status.WorksEnded, Status.ProvisionallyAccepted, Status.FinallyAccepted, Status.Terminated)]
    [InlineData(Kind.ContractorEvaluation, Status.Running, Status.WorksEnded, Status.ProvisionallyAccepted, Status.FinallyAccepted, Status.Terminated)]
    public void Each_document_waits_for_its_stage_of_the_contract(Kind kind, params Status[] allowed)
    {
        static DateTime? Commenced(Status s) => s is Status.Preparing or Status.AwaitingCertification or Status.AwaitingCommencement or Status.Cancelled ? null : Start;
        static DateTime? Ended(Status s) => s is Status.WorksEnded or Status.ProvisionallyAccepted or Status.FinallyAccepted ? End : null;
        Assert.Equal(allowed, Enum.GetValues<Status>().Where(s => SupervisionDocumentRules.StageProblem(kind, s, Commenced(s), Ended(s)) == null));
        // قاعدة الإضافة والإرسال والأرشفة واحدة
        Assert.All(Enum.GetValues<Status>(), s =>
            Assert.Equal(SupervisionDocumentRules.StageProblem(kind, s, Commenced(s), Ended(s)), SupervisionDocumentRules.CreateProblem(kind, s, Commenced(s), Ended(s))));
        // عقد فُسخ قبل مباشرته لا وثيقة استلام له
        Assert.NotNull(SupervisionDocumentRules.StageProblem(kind, Status.Terminated, null, null));
    }

    private static SupervisionDocumentFacts Facts(Kind kind, SupervisionDocumentStatus status = SupervisionDocumentStatus.PendingSignatures, bool scan = false,
        int pending = 0, int paper = 0, int findings = 0, Status contract = Status.WorksEnded, DateTime? effective = null) =>
        new(kind, status, scan, true, effective, contract, Start, contract == Status.Terminated ? null : End, pending, paper, findings);

    [Fact]
    public void An_electronic_document_is_archived_by_its_signatures()
    {
        string? Problem(SupervisionDocumentFacts facts) => SupervisionDocumentRules.ArchiveProblem(facts);
        Assert.Contains("تُرسل للتوقيع أولاً", Problem(Facts(Kind.PenaltyLetter, SupervisionDocumentStatus.Draft)), StringComparison.Ordinal);
        Assert.Contains("تُرسل للتوقيع أولاً", Problem(Facts(Kind.PenaltyLetter, SupervisionDocumentStatus.Rejected)), StringComparison.Ordinal);
        Assert.Equal("الوثيقة مؤرشفة", Problem(Facts(Kind.PenaltyLetter, SupervisionDocumentStatus.Archived)));
        Assert.Equal("لم تكتمل التواقيع (بقي 2)", Problem(Facts(Kind.PenaltyLetter, pending: 2)));
        Assert.Null(Problem(Facts(Kind.PenaltyLetter)));
        // من يوقّع على الورق تلزم صورته: عضو بلا توقيع في النظام، والمقاول ومندوب المالك، والمسلّم والمستلم
        Assert.Equal(SupervisionDocumentRules.NoScan, Problem(Facts(Kind.QualityReport, paper: 1)));
        Assert.Null(Problem(Facts(Kind.QualityReport)));
        Assert.Equal(SupervisionDocumentRules.NoScan, Problem(Facts(Kind.ProvisionalAcceptance)));
        Assert.Null(Problem(Facts(Kind.ProvisionalAcceptance, scan: true)));
        Assert.Equal(SupervisionDocumentRules.NoScan, Problem(Facts(Kind.InvestmentHandover)));
        Assert.Null(Problem(Facts(Kind.FinalAcceptance, contract: Status.ProvisionallyAccepted)));
        // وما تغيّر على العقد بين الإرسال وآخر توقيع يمنعها
        Assert.Contains("مفسوخ", Problem(Facts(Kind.ProvisionalCommittee, contract: Status.Terminated)), StringComparison.Ordinal);
        Assert.Contains("ملاحظات مفتوحة (3)", Problem(Facts(Kind.PriceMatch, findings: 3)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_document_is_submitted_from_a_draft_or_after_a_rejection()
    {
        string? Problem(SupervisionDocumentFacts facts) => SupervisionDocumentRules.SubmitProblem(facts);
        Assert.Null(Problem(Facts(Kind.PriceMatch, SupervisionDocumentStatus.Draft)));
        Assert.Null(Problem(Facts(Kind.PriceMatch, SupervisionDocumentStatus.Rejected)));
        Assert.Equal("الوثيقة بانتظار التواقيع", Problem(Facts(Kind.PriceMatch)));
        Assert.Equal("الوثيقة مؤرشفة", Problem(Facts(Kind.PriceMatch, SupervisionDocumentStatus.Archived)));
        Assert.Contains("بصورتها الموقّعة", Problem(Facts(Kind.EndOfWorks, SupervisionDocumentStatus.Draft)), StringComparison.Ordinal);
        Assert.Contains("قبل المطابقة المالية", Problem(Facts(Kind.PriceMatch, SupervisionDocumentStatus.Draft, findings: 1)), StringComparison.Ordinal);
        Assert.Contains("قبل الاستلام النهائي", Problem(Facts(Kind.FinalAcceptance, SupervisionDocumentStatus.Draft, findings: 1, contract: Status.ProvisionallyAccepted)), StringComparison.Ordinal);

        static SupervisionDocumentContent Content(int inspected = 0, int surveyed = 0, int materials = 0, int prices = 0, int missing = 0, bool archived = true, bool summary = false, bool over = false) =>
            new(inspected, surveyed, materials, prices, missing, archived, summary, over);
        Assert.NotNull(SupervisionDocumentRules.ContentProblem(Kind.QualityReport, Content()));
        Assert.Null(SupervisionDocumentRules.ContentProblem(Kind.QualityReport, Content(inspected: 1)));
        Assert.NotNull(SupervisionDocumentRules.ContentProblem(Kind.QuantitySurvey, Content()));
        Assert.NotNull(SupervisionDocumentRules.ContentProblem(Kind.PriceMatch, Content()));
        Assert.Contains("لم يُؤرشف", SupervisionDocumentRules.ContentProblem(Kind.PriceMatch, Content(prices: 4, archived: false)), StringComparison.Ordinal);
        Assert.NotNull(SupervisionDocumentRules.ContentProblem(Kind.MaterialMatch, Content()));
        Assert.Null(SupervisionDocumentRules.ContentProblem(Kind.MaterialMatch, Content(summary: true)));   // لم يسحب المقاول مواد
        Assert.NotNull(SupervisionDocumentRules.ContentProblem(Kind.FinalAcceptance, Content(archived: false)));
        Assert.Equal("بنود في البطاقة لم تُقيَّم: 29", SupervisionDocumentRules.ContentProblem(Kind.ContractorEvaluation, Content(missing: 29)));
        Assert.Null(SupervisionDocumentRules.ContentProblem(Kind.PenaltyLetter, Content()));
        Assert.Contains("أمر التغيير لم يُعتمد", SupervisionDocumentRules.ContentProblem(Kind.ContractAnnex, Content(archived: false)), StringComparison.Ordinal);
        Assert.Null(SupervisionDocumentRules.ContentProblem(Kind.ContractAnnex, Content()));
        Assert.Contains("مهلة الإنذار انتهت", SupervisionDocumentRules.ContentProblem(Kind.ContractorWarning, Content(over: true)), StringComparison.Ordinal);
        Assert.Null(SupervisionDocumentRules.ContentProblem(Kind.ContractorWarning, Content()));
    }

    [Fact]
    public void What_was_built_on_is_undone_first()
    {
        string? Problem(Kind kind, Status contract, DateTime? effective = null, SupervisionDocumentStatus status = SupervisionDocumentStatus.Archived) =>
            SupervisionDocumentRules.ReturnProblem(Facts(kind, status, contract: contract, effective: effective));
        Assert.Contains("أعد محضر استلامه المؤقت", Problem(Kind.EndOfWorks, Status.ProvisionallyAccepted, End), StringComparison.Ordinal);
        Assert.Contains("أعد محضر استلامه المؤقت", Problem(Kind.Commencement, Status.ProvisionallyAccepted, Start), StringComparison.Ordinal);
        Assert.Contains("أعد محضر استلامه النهائي", Problem(Kind.ProvisionalAcceptance, Status.FinallyAccepted, End), StringComparison.Ordinal);
        Assert.Null(Problem(Kind.ProvisionalAcceptance, Status.ProvisionallyAccepted, End));
        Assert.Null(Problem(Kind.FinalAcceptance, Status.FinallyAccepted, End));
        Assert.NotNull(Problem(Kind.ProvisionalAcceptance, Status.Terminated, End));
        // محضر «مرفوض» أُرشف بلا أثر، وما لا أثر له على العقد
        Assert.Null(Problem(Kind.ProvisionalAcceptance, Status.WorksEnded));
        Assert.Null(Problem(Kind.ContractorEvaluation, Status.FinallyAccepted));
        Assert.Null(Problem(Kind.PenaltyLetter, Status.Terminated));
        // وما ينتظر التواقيع يُسحب مهما كانت المرحلة
        Assert.Null(Problem(Kind.ProvisionalAcceptance, Status.Terminated, status: SupervisionDocumentStatus.PendingSignatures));
        Assert.NotNull(Problem(Kind.ProvisionalAcceptance, Status.WorksEnded, status: SupervisionDocumentStatus.Rejected));
    }
}
