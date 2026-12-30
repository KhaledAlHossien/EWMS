using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Bids.Commands.Create;
using Application.Features.EngineeringSupervision.Bids.Commands.EnterPrice;
using Application.Features.EngineeringSupervision.Bids.Commands.Evaluate;
using Application.Features.EngineeringSupervision.Bids.Queries.GetById;
using Application.Features.EngineeringSupervision.Contracts.Commands.Update;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Create;
using Application.Features.EngineeringSupervision.TenderAwards.Commands.Create;
using Application.Features.EngineeringSupervision.Tenders.Commands.Announce;
using Application.Features.EngineeringSupervision.Tenders.Commands.Approve;
using Application.Features.EngineeringSupervision.Tenders.Commands.Create;
using Application.Features.EngineeringSupervision.Tenders.Commands.StartOpening;
using Application.Features.EngineeringSupervision.Tenders.Queries.GetById;
using Application.Features.EngineeringSupervision.TenderSessions.Commands.Create;
using Domain.Enums.EngineeringSupervision;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>خطوات التعاقد: طلب معلن انتهى تقديمه، وعروضه وعلاماتها وأسعارها، ولجنتا الفض، والمحاضر والترسية</summary>
internal sealed partial class SupervisionWorld
{
    /// <summary>عضوا لجنة الفض المالية؛ والفنية هما عضوا اللجان (Chair وSecond)</summary>
    public const int FinancialChair = 33, FinancialSecond = 34;

    /// <summary>أيام مضت: قرارا اللجنتين، وبداية التقديم، ونهايته</summary>
    private const int CommitteesDay = -30, OpensDay = -20, ClosesDay = -3;

    // ════════════════════ الطلب والإعلان ════════════════════

    public static SupervisionTenderFormDto TenderForm(int projectId, SupervisionTenderPath path = SupervisionTenderPath.Public) => new()
    {
        ProjectId = projectId,
        Title = "تأهيل الرصيف",
        Path = (int)path,
        RequestingParty = "فرع الإشراف",
        Justification = path == SupervisionTenderPath.Direct ? "عمل عاجل" : null,
        BudgetLine = "بند 7",
        ReservationNumber = "ح-12",
        ReservedAmount = 20_000,
        Currency = (int)SupervisionCurrency.Usd,
        EstimatedValue = 10_000,
        MaxDurationDays = 60
    };

    public Task<SupervisionTenderDto> AddTender(SupervisionTenderFormDto form, int user = Head) => As(user, new CreateSupervisionTenderCommand(form));

    public Task<SupervisionTenderDto> Tender(int id, int user = Head) => As(user, new GetSupervisionTenderByIdQuery(id));

    /// <summary>طلب في حالته من أيام، وإن كان مسودة مكتملة فمكتمل منها</summary>
    public void SetTenderSince(int id, int daysAgo) => Change(db =>
    {
        var tender = db.SupervisionTenders.Single(t => t.Id == id);
        tender.StatusSince = Day(-daysAgo);
        if (tender.ReadyAt != null) tender.ReadyAt = Day(-daysAgo);
    });

    /// <summary>طلب معتمد معلن؛ انتهى تقديمه قبل أيام ما لم يُحدَّد غير ذلك</summary>
    public async Task<SupervisionTenderDto> Announce(SupervisionTenderFormDto form, DateTime? closesAt = null)
    {
        var tender = await AddTender(form);
        await As(Head, new ApproveSupervisionTenderCommand(tender.Id, new SupervisionStepDto()));
        return await As(Head, new AnnounceSupervisionTenderCommand(tender.Id, new SupervisionTenderAnnounceDto
        {
            AnnouncementNumber = "إ-9", OpensAt = Day(OpensDay), ClosesAt = closesAt ?? Day(ClosesDay).AddHours(12), ReceivingPlace = "ديوان الفرع"
        }));
    }

    // ════════════════════ العروض ════════════════════

    public async Task<SupervisionBidDto> AddBid(int tenderId, string contractor) =>
        await As(Head, new CreateSupervisionBidCommand(new SupervisionBidFormDto { TenderId = tenderId, ContractorId = (await AddContractor(contractor)).Id, ReceivedAt = Day(OpensDay + 5) }));

    public Task<SupervisionBidDto> Bid(int id, int user = Head) => As(user, new GetSupervisionBidByIdQuery(id));

    public Task<SupervisionTenderDto> StartOpening(int tenderId) => As(Head, new StartSupervisionTenderOpeningCommand(tenderId, new SupervisionStepDto()));

    /// <summary>كل معايير المرحلة بهذه النسبة من علاماتها</summary>
    public async Task<SupervisionBidDto> Score(int bidId, SupervisionTenderPhase phase, decimal share = 1, string? exclusion = null)
    {
        var tender = await Tender((await Bid(bidId)).TenderId);
        return await As(Head, new EvaluateSupervisionBidCommand(bidId, phase, new SupervisionBidEvaluationDto
        {
            Scores = tender.Criteria.Where(c => c.Phase == (int)phase).Select(c => new SupervisionBidScoreFormDto { CriterionId = c.Id, Score = c.MaxScore * share }).ToList(),
            ExclusionReason = exclusion
        }));
    }

    public Task<SupervisionBidDto> Price(int bidId, decimal? price, int? days = 50) =>
        As(Head, new EnterSupervisionBidPriceCommand(bidId, new SupervisionBidPriceFormDto { Price = price, DurationDays = days }));

    public Task<SupervisionGuaranteeDto> InitialGuarantee(int bidId, decimal amount, SupervisionCurrency currency = SupervisionCurrency.Usd,
        SupervisionGuaranteeForm form = SupervisionGuaranteeForm.BankGuarantee) =>
        As(Head, new CreateSupervisionGuaranteeCommand(new SupervisionGuaranteeFormDto
        {
            BidId = bidId,
            Kind = (int)SupervisionGuaranteeKind.Initial,
            Form = (int)form,
            Number = "ت-1",
            BankName = "المصرف التجاري",
            Amount = amount,
            Currency = (int)currency,
            IssueDate = Day(OpensDay)
        }));

    // ════════════════════ اللجنتان والجلسات ════════════════════

    public static SupervisionDocumentFormDto OpeningCommitteeForm(SupervisionDocumentKind kind, params SupervisionCommitteeMemberFormDto[] members) => new()
    {
        Kind = (int)kind,
        Source = (int)SupervisionDocumentSource.Administration,
        DocumentDate = Day(CommitteesDay),
        Members = members.Length > 0 ? [.. members]
            : kind == SupervisionDocumentKind.TechnicalOpeningCommittee ? [.. BothMembers] : [ChairedBy(FinancialChair), With(FinancialSecond)]
    };

    public async Task<SupervisionDocumentDto> AddOpeningCommittee(SupervisionDocumentKind kind, params SupervisionCommitteeMemberFormDto[] members) =>
        await Approve((await AddDocument(OpeningCommitteeForm(kind, members))).Id);

    /// <summary>الموقّعون كلهم، وقرارا لجنتي الفض مؤرشفين</summary>
    public async Task AddOpeningCommittees()
    {
        AddSigners();
        AddUser(FinancialChair, Branch, "م. رئيس اللجنة المالية", SupervisionPermissions.SignAsMember);
        AddUser(FinancialSecond, Branch, "م. عضو اللجنة المالية", SupervisionPermissions.SignAsMember);
        await AddOpeningCommittee(SupervisionDocumentKind.TechnicalOpeningCommittee);
        await AddOpeningCommittee(SupervisionDocumentKind.FinancialOpeningCommittee);
    }

    public static SupervisionTenderSessionFormDto SessionForm(int tenderId, int? recommended = null, string? summary = null) => new()
    {
        TenderId = tenderId,
        DocumentDate = Day(ClosesDay + 1),
        HeldAt = Day(ClosesDay + 1).AddHours(10),
        Place = "قاعة الاجتماعات",
        CountMatches = true,
        NoBanned = true,
        NoKinship = true,
        RecommendedBidId = recommended,
        IsUnanimous = recommended == null ? null : true,
        Summary = summary
    };

    public Task<SupervisionTenderSessionDto> AddSession(SupervisionTenderSessionFormDto form, int user = Head) => As(user, new CreateSupervisionTenderSessionCommand(form));

    /// <summary>محضر جلسة المرحلة الحالية موقّعاً مؤرشفاً</summary>
    public async Task<SupervisionTenderDto> HoldSession(int tenderId, int? recommended = null, string? summary = null)
    {
        await Approve((await AddSession(SessionForm(tenderId, recommended, summary))).Document.Id);
        return await Tender(tenderId);
    }

    public static SupervisionTenderAwardFormDto AwardForm(int tenderId, int? bidId = null, int? reserve = null, string? summary = null) =>
        new() { TenderId = tenderId, BidId = bidId, ReserveBidId = reserve, DocumentDate = Day(ClosesDay + 2), Summary = summary };

    public Task<SupervisionTenderAwardDto> AddAward(SupervisionTenderAwardFormDto form, int user = Head) => As(user, new CreateSupervisionTenderAwardCommand(form));

    /// <summary>مناقصة بعرضين مؤهلين وصلت إلى المالي وأُدخل سعراهما: 9000 ثم 9500</summary>
    public async Task<(SupervisionTenderDto Tender, SupervisionBidDto Cheap, SupervisionBidDto Dear)> Priced(SupervisionTenderFormDto form)
    {
        var tender = await Announce(form);
        var (cheap, dear) = (await AddBid(tender.Id, "شركة النور"), await AddBid(tender.Id, "شركة الأمل"));
        await StartOpening(tender.Id);
        if (form.Path != (int)SupervisionTenderPath.Direct)
        {
            await Score(cheap.Id, SupervisionTenderPhase.Documents, 0.8m);
            await Score(dear.Id, SupervisionTenderPhase.Documents);
            await HoldSession(tender.Id);
        }
        await Price(cheap.Id, 9_000);
        await Price(dear.Id, 9_500);
        return (await Tender(tender.Id), await Bid(cheap.Id), await Bid(dear.Id));
    }

    /// <summary>أُرسيت على الأرخص، والآخر احتياط</summary>
    public async Task<(SupervisionTenderDto Tender, SupervisionBidDto Winner, SupervisionBidDto Reserve)> Awarded(SupervisionTenderFormDto form)
    {
        var (tender, cheap, dear) = await Priced(form);
        await HoldSession(tender.Id, cheap.Id);
        await Approve((await AddAward(AwardForm(tender.Id, reserve: dear.Id))).Document.Id);
        return (await Tender(tender.Id), await Bid(cheap.Id), await Bid(dear.Id));
    }

    /// <summary>بنود عقد جاء من عرض بسعر إجمالي: كلها بهذا السعر</summary>
    public async Task<SupervisionContractDto> PriceItems(int contractId, decimal price)
    {
        var contract = await Contract(contractId);
        return await As(Head, new UpdateSupervisionContractCommand(contractId, ContractForm(contract.ProjectId, contract.ContractorId, null,
            [.. contract.Items.Select(i => new SupervisionContractItemFormDto { Id = i.Id, BoqItemId = i.BoqItemId, Quantity = i.Quantity, UnitPrice = price })])));
    }

    /// <summary>إخطار الفائز ومهلته</summary>
    public async Task<SupervisionDocumentDto> Notice(int tenderId, DateTime? until = null) => await Approve((await AddDocument(new SupervisionDocumentFormDto
    {
        Kind = (int)SupervisionDocumentKind.AwardNotice,
        TenderId = tenderId,
        Source = (int)SupervisionDocumentSource.Administration,
        DocumentDate = Day(ClosesDay + 2),
        ValidUntil = until ?? Day(10)
    })).Id);
}
