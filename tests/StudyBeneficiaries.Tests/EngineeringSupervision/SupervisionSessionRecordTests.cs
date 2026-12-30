using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents.Queries.GetPrint;
using Application.Features.EngineeringSupervision.TenderAwards.Commands.Delete;
using Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract;
using Application.Features.EngineeringSupervision.Tenders.Commands.WinnerWithdrew;
using Application.Features.EngineeringSupervision.TenderSessions.Queries.GetById;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Path = Domain.Enums.EngineeringSupervision.SupervisionTenderPath;
using Phase = Domain.Enums.EngineeringSupervision.SupervisionTenderPhase;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>المحضر المؤرشف يبقى كما وُقّع مهما جرى بعده، والإخطار مربوط بكتاب ترسيته</summary>
public sealed class SupervisionSessionRecordTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private async Task<SupervisionTenderSessionDto> Minutes(int tenderId, Phase phase, int user = Head) =>
        await _w.As(user, new GetSupervisionTenderSessionByIdQuery((await _w.Tender(tenderId)).Papers.Last(p => p.Phase == (int)phase).DocumentId));

    private static (string Status, decimal? Docs, decimal? Technical, decimal? Price, int? Rank) Line(SupervisionTenderSessionDto session, int bidId) =>
        session.Bids.Single(b => b.Id == bidId) is var b ? (b.StatusName, b.DocsScore, b.TechnicalScore, b.Price, b.Rank) : default;

    [Fact]
    public async Task Archived_minutes_keep_their_table_after_the_award_and_a_withdrawal()
    {
        await _w.AddOpeningCommittees();
        var (tender, winner, reserve) = await _w.Awarded(TenderForm((await _w.Open()).Id));
        async Task Same()
        {
            var financial = await Minutes(tender.Id, Phase.Financial);
            Assert.Equal((("مؤهل", 80m, null, 9_000m, 1), ("مؤهل", 100m, null, 9_500m, 2)), (Line(financial, winner.Id), Line(financial, reserve.Id)));
            Assert.All(financial.Bids, b => Assert.Null(b.ExclusionReason));
            var documents = await Minutes(tender.Id, Phase.Documents);
            Assert.Equal((("مؤهل", 80m, null, null, null), ("مؤهل", 100m, null, null, null)), (Line(documents, winner.Id), Line(documents, reserve.Id)));
        }
        Assert.Equal("مرسى عليه", (await _w.Bid(winner.Id)).StatusName);
        await Same();
        await _w.As(Head, new RecordSupervisionTenderWinnerWithdrawalCommand(tender.Id, new SupervisionReasonDto { Reason = "امتنع" }));
        Assert.Equal(("منسحب", "امتنع"), ((await _w.Bid(winner.Id)).StatusName, (await _w.Bid(winner.Id)).ExclusionReason));
        await Same();

        // ما أُرشف قبل الترحيل: يُثبَّت من حاله الآن مرة واحدة، والفائز المنسحب كان ينافس
        _w.Change(db => db.SupervisionTenderSessionResults.RemoveRange(db.SupervisionTenderSessionResults));
        await _w.Background<DataContext, int>(async db =>
        {
            await DbSeeder.BackfillTenderSessionResultsAsync(db);
            await DbSeeder.BackfillTenderSessionResultsAsync(db);
            return 0;
        });
        Assert.Equal(4, _w.Read(db => db.SupervisionTenderSessionResults.Count()));
        await Same();
    }

    [Fact]
    public async Task Minutes_follow_the_offers_while_they_are_a_draft()
    {
        await _w.AddOpeningCommittees();
        var form = TenderForm((await _w.Open()).Id);
        form.Currency = (int)SupervisionCurrency.Syp;
        var (tender, cheap, dear) = await _w.Priced(form);
        await _w.HoldSession(tender.Id, cheap.Id);
        var financial = await Minutes(tender.Id, Phase.Financial);
        Assert.Equal(((int)SupervisionCurrency.Syp, "ليرة سورية"), (financial.Currency, financial.CurrencyName));
        Assert.Equal(2, _w.Read(db => db.SupervisionTenderSessionResults.Count(r => r.SessionDocumentId == financial.Document.Id)));

        await _w.ToDraft(financial.Document.Id);
        Assert.Equal(0, _w.Read(db => db.SupervisionTenderSessionResults.Count(r => r.SessionDocumentId == financial.Document.Id)));
        await _w.Price(cheap.Id, 9_700);
        financial = await Minutes(tender.Id, Phase.Financial);
        Assert.Equal((("مؤهل", 80m, null, 9_700m, 2), ("مؤهل", 100m, null, 9_500m, 1)), (Line(financial, cheap.Id), Line(financial, dear.Id)));
        financial = await _w.As(Head, new Application.Features.EngineeringSupervision.TenderSessions.Commands.Update.UpdateSupervisionTenderSessionCommand(
            financial.Document.Id, SessionForm(tender.Id, dear.Id)));
        await _w.Approve(financial.Document.Id);
        Assert.Equal(1, Line(await Minutes(tender.Id, Phase.Financial), dear.Id).Rank);
    }

    [Fact]
    public async Task Each_phase_lists_what_it_opened_with_its_own_results()
    {
        await _w.AddOpeningCommittees();
        var tender = await _w.Announce(TenderForm((await _w.Open()).Id, Path.MultiStage));
        var bids = new List<SupervisionBidDto> { await _w.AddBid(tender.Id, "أ"), await _w.AddBid(tender.Id, "ب"), await _w.AddBid(tender.Id, "ج") };
        await _w.StartOpening(tender.Id);
        await _w.Score(bids[0].Id, Phase.Documents);
        await _w.Score(bids[1].Id, Phase.Documents);
        await _w.Score(bids[2].Id, Phase.Documents, 0.2m);
        await _w.HoldSession(tender.Id);
        await _w.Score(bids[0].Id, Phase.Technical, 0.9m);
        await _w.Score(bids[1].Id, Phase.Technical, 0.5m);
        await _w.HoldSession(tender.Id);
        await _w.Price(bids[0].Id, 1_000);
        await _w.HoldSession(tender.Id, bids[0].Id);
        await _w.Approve((await _w.AddAward(AwardForm(tender.Id))).Document.Id);

        var documents = await Minutes(tender.Id, Phase.Documents);
        Assert.Equal(["مؤهل", "مؤهل", "مستبعد"], documents.Bids.OrderBy(b => b.Id).Select(b => b.StatusName));
        Assert.All(documents.Bids, b => Assert.Null(b.TechnicalScore));
        Assert.NotNull(documents.Bids.Single(b => b.Id == bids[2].Id).ExclusionReason);
        var technical = await Minutes(tender.Id, Phase.Technical);
        Assert.Equal([("ناجح فنياً", 90m), ("راسب فنياً", 50m)], technical.Bids.OrderBy(b => b.Id).Select(b => (b.StatusName, b.TechnicalScore!.Value)));
        Assert.All(technical.Bids, b => Assert.Null(b.Price));
        var financial = await Minutes(tender.Id, Phase.Financial);
        var only = Assert.Single(financial.Bids);
        Assert.Equal((bids[0].Id, 1_000m, 1, 94m), (only.Id, only.Price, only.Rank, only.FinalPercent));   // 90 × 60% + 100 × 40%
    }

    [Fact]
    public async Task A_notice_names_the_award_it_announces()
    {
        await _w.AddOpeningCommittees();
        var (tender, winner, reserve) = await _w.Awarded(TenderForm((await _w.Open()).Id));
        var award = _w.Read(db => db.SupervisionDocuments.Single(d => d.Kind == SupervisionDocumentKind.TenderAward));
        var notice = await _w.Notice(tender.Id);
        var shown = (await _w.Header(notice.Id)).Tender!.Award!;
        Assert.Equal((award.Id, award.PaperNumber ?? award.Number, award.DocumentDate, "شركة النور", 9_000m, 50, "دولار أمريكي"),
            (shown.DocumentId, shown.Number, shown.DocumentDate, shown.WinnerName, shown.Value, shown.DurationDays, shown.CurrencyName));
        Assert.Equal(award.Id, (await _w.As(Head, new GetSupervisionDocumentPrintQuery(notice.Id))).Document.Tender!.Award!.DocumentId);
        Assert.Null((await _w.Header(award.Id)).Tender!.Award);   // للإخطار وحده

        // انسحب الفائز: الإخطار المؤرشف يبقى على ترسيته، ومسودة إخطار قديمة تصير للجديدة
        await _w.As(Head, new RecordSupervisionTenderWinnerWithdrawalCommand(tender.Id, new SupervisionReasonDto { Reason = "امتنع" }));
        var second = await _w.AddAward(AwardForm(tender.Id, reserve.Id, summary: "الاحتياط"));
        await _w.Approve(second.Document.Id);
        Assert.Equal(award.Id, (await _w.Header(notice.Id)).Tender!.Award!.DocumentId);
        var next = await _w.Notice(tender.Id);
        shown = (await _w.Header(next.Id)).Tender!.Award!;
        Assert.Equal((second.Document.Id, "شركة الأمل", 9_500m), (shown.DocumentId, shown.WinnerName, shown.Value));

        // كتاب ترسية أُخطر به لا يُحذف
        await _w.ToDraft(next.Id);
        await _w.ToDraft(second.Document.Id);
        Assert.Contains(next.Number, (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionTenderAwardCommand(second.Document.Id)))).Message);
        await _w.Approve(second.Document.Id);
        await _w.Approve(next.Id);
        Assert.Equal(second.Document.Id, (await _w.Header(next.Id)).Tender!.Award!.DocumentId);
    }
}
