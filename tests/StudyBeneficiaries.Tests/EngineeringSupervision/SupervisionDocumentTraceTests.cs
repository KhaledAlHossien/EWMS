using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByDocument;
using Application.Features.EngineeringSupervision.Attachments.Commands.Delete;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Documents.Queries.GetPrint;
using Application.Features.Users.Queries.GetMe;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using ContractStatus = Domain.Enums.EngineeringSupervision.SupervisionContractStatus;
using Kind = Domain.Enums.EngineeringSupervision.SupervisionDocumentKind;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>ما يبقى من الوثيقة: سجلها وتواقيع جولاتها السابقة، وحالة العقد يوم كُتبت، والتوقيع المحفوظ لمن سيوقّع</summary>
public sealed class SupervisionDocumentTraceTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionDocumentTraceTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    private static int BranchHead => SignerOf(SupervisionSignerRole.BranchHead);

    private Task<PagedResultDto<SupervisionActivityLogDto>> Log(int documentId, int user = Head, int page = 1, int pageSize = 50) =>
        _w.As(user, new GetSupervisionDocumentLogQuery(documentId, page, pageSize));

    [Fact]
    public async Task My_profile_says_whether_i_have_a_signature_to_print()
    {
        Assert.False((await _w.As(BranchHead, new GetMeQuery())).HasSignature);
        _w.SaveSignature(BranchHead, "data:image/png;base64,AAAA");
        Assert.True((await _w.As(BranchHead, new GetMeQuery())).HasSignature);
        _w.Change(db => db.UserSignatures.Single().IsCurrent = false);   // أزاله من ملفه
        Assert.False((await _w.As(BranchHead, new GetMeQuery())).HasSignature);
    }

    // ════════════════════ السجل ════════════════════

    [Fact]
    public async Task The_log_of_a_document_keeps_the_signatures_a_new_round_removes()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id);
        var other = await _w.AddDocument(DocumentForm(project.Id, Kind.OtherPaper));
        var order = await _w.AddDocument(CommitteeForm(project.Id, contract.Id));
        var sent = await _w.Submit(order.Id);
        await _w.Decide(sent.Signatures.Single().Id, BranchHead, SupervisionApprovalDecision.Rejected, "أضيفوا عضواً من المالية");
        var again = await _w.Submit(order.Id);
        Assert.Equal((int)SupervisionApprovalDecision.Pending, again.Signatures.Single().Decision);   // تواقيع الجولة الأولى مُحيت من الوثيقة
        await _w.Decide(again.Signatures.Single().Id, BranchHead);

        var log = await Log(order.Id);
        Assert.Contains(log.Items, l => l.UserId == BranchHead && l.Details!.Contains("أضيفوا عضواً من المالية", StringComparison.Ordinal));
        Assert.Equal(log.TotalCount, log.Items.Count);
        Assert.All(log.Items, l => Assert.Equal(((int)SupervisionEntityType.Document, order.Id), (l.EntityType, l.EntityId)));
        Assert.StartsWith("أضاف", log.Items[^1].Title, StringComparison.Ordinal);   // الأحدث أولاً
        Assert.Equal((log.TotalCount, 1, log.Items[1].Id), ((await Log(order.Id, page: 2, pageSize: 1)).TotalCount, (await Log(order.Id, page: 2, pageSize: 1)).Items.Count, (await Log(order.Id, page: 2, pageSize: 1)).Items[0].Id));

        // من لا يرى الوثيقة لا يرى سجلها
        _w.AddUser(20, Branch, "سجل فقط", SupervisionPermissions.ViewActivityLog);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Log(order.Id, 20));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Log(order.Id, Stranger));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Log(999));
        Assert.Single((await Log(other.Id)).Items);
    }

    [Fact]
    public async Task Its_attachments_are_in_the_log_even_after_they_are_deleted_and_so_is_a_committee_with_no_project()
    {
        var order = await _w.AddDocument(OpeningCommitteeForm(Kind.TechnicalOpeningCommittee));
        var kept = await _w.Attach(SupervisionEntityType.Document, order.Id, "باقٍ.pdf");
        var gone = await _w.Attach(SupervisionEntityType.Document, order.Id, "محذوف.pdf");
        await _w.As(Head, new DeleteSupervisionAttachmentCommand(gone.Id));
        var titles = (await Log(order.Id)).Items.Select(l => l.Title).ToList();
        Assert.Contains(titles, t => t.Contains("باقٍ.pdf", StringComparison.Ordinal));
        Assert.Contains(titles, t => t.StartsWith("حذف المرفق «محذوف.pdf»", StringComparison.Ordinal));
        Assert.Equal(3, titles.Count);   // الإضافة، والمرفق الباقي، وحذف الآخر
        Assert.NotEqual(0, kept.Id);
    }

    // ════════════════════ حالة العقد يوم الوثيقة ════════════════════

    private static SupervisionContract Whole(ContractStatus status = ContractStatus.FinallyAccepted) => new()
    {
        Status = status,
        StatusSince = new DateTime(2026, 12, 20),
        ContractDate = new DateTime(2026, 1, 10),
        CertifiedDate = new DateTime(2026, 1, 20),
        CommencementDate = new DateTime(2026, 2, 1),
        ActualEndDate = new DateTime(2026, 5, 1)
    };

    private static readonly Dictionary<Kind, DateTime> Accepted = new()
    {
        [Kind.ProvisionalAcceptance] = new(2026, 6, 1),
        [Kind.FinalAcceptance] = new(2026, 12, 1)
    };

    [Theory]
    [InlineData(Kind.OtherPaper, "2026-01-09", ContractStatus.Preparing)]
    [InlineData(Kind.OtherPaper, "2026-01-10", ContractStatus.AwaitingCertification)]
    [InlineData(Kind.OtherPaper, "2026-01-31", ContractStatus.AwaitingCommencement)]
    [InlineData(Kind.FieldVisit, "2026-02-01", ContractStatus.Running)]
    [InlineData(Kind.QuantityReport, "2026-04-30", ContractStatus.Running)]
    [InlineData(Kind.QuantitySurvey, "2026-05-01", ContractStatus.WorksEnded)]
    [InlineData(Kind.QualityReport, "2026-06-01", ContractStatus.WorksEnded)]                 // يوم الاستلام نفسه: التقرير يسبق المحضر
    [InlineData(Kind.QualityReport, "2026-06-02", ContractStatus.ProvisionallyAccepted)]
    [InlineData(Kind.InvestmentHandover, "2026-06-01", ContractStatus.ProvisionallyAccepted)] // وهذا يتبعه
    [InlineData(Kind.FinalCommittee, "2026-12-01", ContractStatus.ProvisionallyAccepted)]
    [InlineData(Kind.ContractorEvaluation, "2026-12-01", ContractStatus.FinallyAccepted)]
    // ما تغيّره الوثيقة نفسها يأتي بعدها، ولو كُتبت بعد تاريخه
    [InlineData(Kind.Commencement, "2026-02-03", ContractStatus.AwaitingCommencement)]
    [InlineData(Kind.EndOfWorks, "2026-05-04", ContractStatus.Running)]
    [InlineData(Kind.ProvisionalAcceptance, "2026-06-02", ContractStatus.WorksEnded)]
    [InlineData(Kind.FinalAcceptance, "2026-12-02", ContractStatus.ProvisionallyAccepted)]
    public void The_stage_on_the_paper_is_the_one_of_its_day(Kind kind, string day, ContractStatus expected) =>
        Assert.Equal(expected, SupervisionDocumentRules.StatusOn(kind, DateTime.Parse(day, System.Globalization.CultureInfo.InvariantCulture), Whole(), Accepted));

    [Fact]
    public void A_terminated_contract_was_running_before_that_day()
    {
        var contract = Whole(ContractStatus.Terminated);
        contract.ActualEndDate = null;
        Assert.Equal(ContractStatus.Running, SupervisionDocumentRules.StatusOn(Kind.QualityReport, new(2026, 12, 19), contract, new Dictionary<Kind, DateTime>()));
        Assert.Equal(ContractStatus.Terminated, SupervisionDocumentRules.StatusOn(Kind.QualityReport, new(2026, 12, 20), contract, new Dictionary<Kind, DateTime>()));
    }

    [Fact]
    public async Task The_print_keeps_the_stage_after_the_contract_moves_on()
    {
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 80, 20);
        var quality = await _w.AddQualityReport(QualityForm(contract.Id, Day(-15)));
        var paper = await _w.AddDocument(DocumentForm(project.Id, Kind.OtherPaper));
        async Task<(int?, string?)> Stage(int id)
        {
            var print = await _w.As(Head, new GetSupervisionDocumentPrintQuery(id));
            return (print.ContractStatusAtDate, print.ContractStatusAtDateName);
        }
        var ended = ((int?)ContractStatus.WorksEnded, SupervisionRules.Name(ContractStatus.WorksEnded));
        Assert.Equal(ended, await Stage(quality.Document.Id));
        await _w.AddCommittee(project.Id, contract.Id);
        var report = await _w.AddAcceptance(AcceptanceForm(contract.Id, Day(-6)));
        await _w.Approve(report.Document.Id);
        Assert.Equal(ContractStatus.ProvisionallyAccepted, (ContractStatus)(await _w.Contract(contract.Id)).Status);
        Assert.Equal(ended, await Stage(quality.Document.Id));
        Assert.Equal(ended, await Stage(report.Document.Id));
        Assert.Equal((null, null), await Stage(paper.Id));   // وثيقة للمشروع كله
    }
}
