using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Acceptances.Commands.Create;
using Application.Features.EngineeringSupervision.Approvals;
using Application.Features.EngineeringSupervision.Approvals.Commands.Decide;
using Application.Features.EngineeringSupervision.Documents.Commands.Submit;
using Application.Features.EngineeringSupervision.Documents.Queries.GetById;
using Application.Features.EngineeringSupervision.QualityReports.Commands.Create;
using Domain.Entities.Identity;
using Domain.Enums.EngineeringSupervision;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>خطوات الاستلام: عقد انتهت أعماله، وموقّع لكل صفة، والإرسال والتوقيع حتى الأرشفة، ولجنة الاستلام ومحضراه</summary>
internal sealed partial class SupervisionWorld
{
    /// <summary>عضوا اللجان في الاختبارات: لكل منهما توقيع محاضر اللجان وحده</summary>
    public const int Chair = 31, Second = 32;

    /// <summary>من يوقّع بصفة: له صلاحيتها وحدها</summary>
    public static int SignerOf(SupervisionSignerRole role) => 40 + (int)role;

    /// <summary>عضوا اللجان، وموقّع لكل منصب</summary>
    public void AddSigners()
    {
        AddUser(Chair, Branch, "م. رئيس اللجنة", SupervisionPermissions.SignAsMember);
        AddUser(Second, Branch, "م. عضو اللجنة", SupervisionPermissions.SignAsMember);
        foreach (var role in Enum.GetValues<SupervisionSignerRole>())
            AddUser(SignerOf(role), Branch, $"موقّع {SupervisionRules.Name(role)}", SupervisionSigningRules.PermissionOf(role));
    }

    /// <summary>صورة توقيع محفوظة: تحل محل الحالية</summary>
    public int SaveSignature(int userId, string image)
    {
        Change(db =>
        {
            foreach (var old in db.UserSignatures.Where(s => s.UserId == userId && s.IsCurrent)) old.IsCurrent = false;
            db.UserSignatures.Add(new UserSignature { UserId = userId, Image = image, IsCurrent = true, CreatedAt = DateTime.UtcNow });
        });
        return Read(db => db.UserSignatures.Single(s => s.UserId == userId && s.IsCurrent).Id);
    }

    // ════════════════════ العقد ════════════════════

    /// <summary>كتاب انتهاء الأعمال مؤرشفاً</summary>
    public async Task<SupervisionDocumentDto> EndWorks(int projectId, int contractId, int endedDaysAgo) =>
        await Archive((await AddDocument(DocumentForm(projectId, SupervisionDocumentKind.EndOfWorks, contractId, Day(-endedDaysAgo)))).Id);

    /// <summary>عقد مدته 90 يوماً انتهت أعماله</summary>
    public async Task<SupervisionContractDto> AddEnded(int projectId, int startedDaysAgo = 80, int endedDaysAgo = 20, params SupervisionContractItemFormDto[] items)
    {
        var contract = await AddRunning(projectId, startedDaysAgo, items);
        await EndWorks(projectId, contract.Id, endedDaysAgo);
        return await Contract(contract.Id);
    }

    /// <summary>عقد استُلم مؤقتاً من أيام، وضمانه سنة من يوم الكشف</summary>
    public async Task<SupervisionContractDto> AddAccepted(int projectId, int acceptedDaysAgo = 10)
    {
        var contract = await AddEnded(projectId, acceptedDaysAgo + 80, acceptedDaysAgo + 5);
        await AddCommittee(projectId, contract.Id);
        await Approve((await AddAcceptance(AcceptanceForm(contract.Id, Day(-acceptedDaysAgo)))).Document.Id);
        return await Contract(contract.Id);
    }

    // ════════════════════ التوقيع ════════════════════

    public Task<SupervisionDocumentDto> Header(int documentId, int user = Head) => As(user, new GetSupervisionDocumentByIdQuery(documentId));

    public Task<SupervisionDocumentDto> Submit(int documentId, int user = Head) => As(user, new SubmitSupervisionDocumentCommand(documentId, null));

    public Task<SupervisionDocumentDto> Decide(int signatureId, int user, SupervisionApprovalDecision decision = SupervisionApprovalDecision.Approved,
        string? note = null, decimal? deduction = null) =>
        As(user, new DecideSupervisionApprovalCommand(signatureId, new SupervisionDecisionDto { Decision = (int)decision, Note = note, DeductionAmount = deduction }));

    /// <summary>صاحب التوقيع: العضو نفسه، أو من له صلاحية المنصب وحدها</summary>
    public static int SignerOf(SupervisionSignatureDto signature) => signature.Role is int role ? SignerOf((SupervisionSignerRole)role) : signature.UserId!.Value;

    public static List<SupervisionSignatureDto> Waiting(SupervisionDocumentDto document)
    {
        var pending = document.Signatures.Where(s => s.Decision == (int)SupervisionApprovalDecision.Pending).ToList();
        return pending.Where(s => s.Step == pending.Min(p => p.Step)).ToList();
    }

    /// <summary>يوقّع كلٌ ما ينتظره خطوة بعد خطوة حتى تكتمل</summary>
    public async Task<SupervisionDocumentDto> SignAll(int documentId)
    {
        for (var document = await Header(documentId); ; document = await Header(documentId))
        {
            if (Waiting(document) is not { Count: > 0 } waiting) return document;
            foreach (var signature in waiting) await Decide(signature.Id, SignerOf(signature));
        }
    }

    /// <summary>من المسودة إلى الأرشيف: تُرسل، وتُرفع صورتها إن لزمت، ويوقّعها كل أصحابها</summary>
    public async Task<SupervisionDocumentDto> Approve(int documentId)
    {
        if ((await Submit(documentId)) is { NeedsScan: true, HasSignedScan: false }) await Scan(documentId);
        return await SignAll(documentId);
    }

    // ════════════════════ اللجان والمحاضر ════════════════════

    public static SupervisionCommitteeMemberFormDto ChairedBy(int? userId, string? name = null) =>
        new() { UserId = userId, Name = name, Role = (int)SupervisionCommitteeRole.Chairman, JobTitle = "مدير المكتب الفني" };

    public static SupervisionCommitteeMemberFormDto With(int? userId, string? name = null) =>
        new() { UserId = userId, Name = name, Role = (int)SupervisionCommitteeRole.Member };

    /// <summary>لجنة من عضوي الاختبارات</summary>
    public static SupervisionCommitteeMemberFormDto[] BothMembers => [ChairedBy(Chair), With(Second)];

    public static SupervisionDocumentFormDto CommitteeForm(int projectId, int contractId, SupervisionDocumentKind kind = SupervisionDocumentKind.ProvisionalCommittee,
        params SupervisionCommitteeMemberFormDto[] members)
    {
        var form = DocumentForm(projectId, kind, contractId);
        form.Source = (int)SupervisionDocumentSource.Administration;
        form.Members = members.Length > 0 ? [.. members] : [.. BothMembers];
        return form;
    }

    /// <summary>قرار تشكيل لجنة وقّعه رئيس الفرع</summary>
    public async Task<SupervisionDocumentDto> AddCommittee(int projectId, int contractId, SupervisionDocumentKind kind = SupervisionDocumentKind.ProvisionalCommittee,
        params SupervisionCommitteeMemberFormDto[] members) =>
        await Approve((await AddDocument(CommitteeForm(projectId, contractId, kind, members))).Id);

    public static SupervisionAcceptanceFormDto AcceptanceForm(int contractId, DateTime inspection, SupervisionDocumentKind kind = SupervisionDocumentKind.ProvisionalAcceptance,
        SupervisionAcceptanceResult result = SupervisionAcceptanceResult.Accepted) => new()
    {
        Kind = (int)kind,
        ContractId = contractId,
        DocumentDate = inspection,
        InspectionDate = inspection,
        Result = (int)result,
        CommitteeNotes = result == SupervisionAcceptanceResult.Accepted ? null : "تشققات في الرصيف"
    };

    public Task<SupervisionAcceptanceDto> AddAcceptance(SupervisionAcceptanceFormDto form, int user = Head) => As(user, new CreateSupervisionAcceptanceCommand(form));

    public static SupervisionQualityReportFormDto QualityForm(int contractId, DateTime visitedAt, params SupervisionVisitFindingFormDto[] findings) => new()
    {
        ContractId = contractId,
        DocumentDate = visitedAt.Date,
        VisitedAt = visitedAt,
        CheckedReferences = [(int)SupervisionCheckedReferences.ContractAndAnnexes, (int)SupervisionCheckedReferences.Boq],
        Members = [.. BothMembers],
        Checks = [new() { Subject = "الرصيف", Reference = "معاينة", Result = (int)SupervisionCheckResult.Conforming }],
        Findings = [.. findings]
    };

    public Task<SupervisionQualityReportDto> AddQualityReport(SupervisionQualityReportFormDto form, int user = Head) => As(user, new CreateSupervisionQualityReportCommand(form));
}
