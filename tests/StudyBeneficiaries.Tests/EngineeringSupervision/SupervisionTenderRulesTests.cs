using Application.Features.EngineeringSupervision.Approvals;
using Application.Features.EngineeringSupervision.Tenders;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Xunit;
using Bid = Domain.Enums.EngineeringSupervision.SupervisionBidStatus;
using Kind = Domain.Enums.EngineeringSupervision.SupervisionDocumentKind;
using Path = Domain.Enums.EngineeringSupervision.SupervisionTenderPath;
using Phase = Domain.Enums.EngineeringSupervision.SupervisionTenderPhase;
using Status = Domain.Enums.EngineeringSupervision.SupervisionTenderStatus;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>قواعد التعاقد المجردة: مراحل كل مسار، ونتيجة التقييم، والتنسيب، وعودة المنسحب، ومن يوقّع</summary>
public sealed class SupervisionTenderRulesTests
{
    [Fact]
    public void Each_path_opens_its_own_envelopes_in_order()
    {
        Assert.Equal(Status.FinancialOpening, SupervisionTenderRules.FirstOpening(Path.Direct));
        Assert.Equal(Status.DocumentsOpening, SupervisionTenderRules.FirstOpening(Path.Public));
        Assert.Equal(Status.FinancialOpening, SupervisionTenderRules.AfterDocuments(Path.Public));
        Assert.Equal(Status.TechnicalEvaluation, SupervisionTenderRules.AfterDocuments(Path.MultiStage));
        Assert.Equal([Bid.Received, Bid.Qualified, Bid.TechnicallyPassed], Enum.GetValues<Path>().Select(SupervisionTenderRules.Finalist));
        Assert.Equal([0, 7, 11], Enum.GetValues<Path>().Select(p => SupervisionTenderRules.DefaultCriteria(p).Count));
        Assert.Equal((100m, 100m), (SupervisionTenderRules.DefaultCriteria(Path.MultiStage).Where(c => c.Phase == Phase.Documents).Sum(c => c.MaxScore),
            SupervisionTenderRules.DefaultCriteria(Path.MultiStage).Where(c => c.Phase == Phase.Technical).Sum(c => c.MaxScore)));
        foreach (var phase in Enum.GetValues<Phase>()) Assert.Equal(phase, SupervisionTenderRules.PhaseOf(SupervisionTenderRules.StatusOf(phase)));
    }

    [Fact]
    public void Offers_are_ranked_by_price_and_multi_stage_ones_by_the_weighted_result()
    {
        // بالسعر: المتساويان في رتبة واحدة، ومن بعدهما الثالث
        var cheapest = SupervisionTenderRules.Rank(Path.Public, null, 0, [(1, null, 100m), (2, null, 80m), (3, null, 80m)]);
        Assert.Equal([3, 1, 1], new[] { 1, 2, 3 }.Select(id => cheapest[id].Rank));
        Assert.Equal((80m, null, null), (cheapest[1].FinancialPercent, cheapest[1].TechnicalPercent, cheapest[1].FinalPercent));

        // 90/100 × 60% + 80/100 × 40% = 86، و70% × 60% + 100% × 40% = 82
        var weighted = SupervisionTenderRules.Rank(Path.MultiStage, 60, 100, [(1, 90m, 100m), (2, 70m, 80m)]);
        Assert.Equal((1, 90m, 80m, 86m), (weighted[1].Rank, weighted[1].TechnicalPercent, weighted[1].FinancialPercent, weighted[1].FinalPercent));
        Assert.Equal((2, 82m), (weighted[2].Rank, weighted[2].FinalPercent));
        // علامة من 130 تُحسب من مئة؛ والتساوي في النتيجة يحسمه السعر
        Assert.Equal(50m, SupervisionTenderRules.Rank(Path.MultiStage, 60, 130, [(1, 65m, 10m)])[1].TechnicalPercent);
        var tie = SupervisionTenderRules.Rank(Path.MultiStage, 100, 100, [(1, 80m, 200m), (2, 80m, 100m)]);
        Assert.Equal((2, 1), (tie[1].Rank, tie[2].Rank));
        Assert.Empty(SupervisionTenderRules.Rank(Path.Public, null, 0, []));
        // عرض وحيد: يُنصح بالفشل بعد إعلان، وبإثبات الحصرية في الشراء المباشر
        Assert.Contains("إعلان الفشل", SupervisionTenderRules.LoneBid(Path.Public));
        Assert.Contains("حصرية", SupervisionTenderRules.LoneBid(Path.Direct));
        Assert.Equal((90m, null, null), (SupervisionTenderRules.PercentOf(9, 10), SupervisionTenderRules.PercentOf(null, 10), SupervisionTenderRules.PercentOf(9, null)));
    }

    [Fact]
    public void An_offer_fails_for_the_committee_reason_then_a_missing_condition_then_the_guarantee_then_the_score()
    {
        static SupervisionTenderCriterion Criterion(string title, bool mandatory) => new() { Title = title, MaxScore = 50, IsMandatory = mandatory };
        (SupervisionTenderCriterion, decimal) registry = (Criterion("السجل", true), 0m), work = (Criterion("أعمال مشابهة", false), 50m);
        Assert.Equal("تلاعب", SupervisionTenderRules.FailureReason([registry, work], 60, "تلاعب", "بلا تأمين"));
        Assert.Equal("شرط لازم غير متوفر: السجل", SupervisionTenderRules.FailureReason([registry, work], 60, null, "بلا تأمين"));
        Assert.Equal("بلا تأمين", SupervisionTenderRules.FailureReason([work], 60, null, "بلا تأمين"));
        Assert.Equal("علامته 50 أقل من حد النجاح 60", SupervisionTenderRules.FailureReason([work], 60, null, null));
        Assert.Null(SupervisionTenderRules.FailureReason([work], 50, null, null));

        SupervisionGuarantee Held(decimal amount, SupervisionCurrency currency = SupervisionCurrency.Usd, SupervisionGuaranteeForm form = SupervisionGuaranteeForm.Cash,
            SupervisionGuaranteeStatus status = SupervisionGuaranteeStatus.Held) => new() { Amount = amount, Currency = currency, Form = form, Status = status };
        string? Problem(decimal required, params SupervisionGuarantee[] held) => SupervisionTenderRules.GuaranteeProblem(required, SupervisionCurrency.Usd, held);
        Assert.Null(Problem(0));
        Assert.Equal("لم يُقدَّم التأمين الأولي المطلوب", Problem(100));
        Assert.Equal("لم يُقدَّم التأمين الأولي المطلوب", Problem(100, Held(500, SupervisionCurrency.Syp), Held(500, status: SupervisionGuaranteeStatus.Released)));
        Assert.Contains("أقل من المطلوب 100", Problem(100, Held(60)));
        Assert.Null(Problem(100, Held(60), Held(40)));
        Assert.Null(Problem(100, Held(0, form: SupervisionGuaranteeForm.Exemption)));
    }

    [Theory]
    [InlineData(Path.Public, Status.Receiving, null, null, Bid.Received)]
    [InlineData(Path.Public, Status.DocumentsOpening, null, null, Bid.Received)]
    [InlineData(Path.Public, Status.DocumentsOpening, 80, null, Bid.Qualified)]
    [InlineData(Path.Public, Status.FinancialOpening, 80, null, Bid.Qualified)]
    [InlineData(Path.Public, Status.FinancialOpening, null, null, null)]          // انسحب قبل تقييم وثائقه
    [InlineData(Path.Direct, Status.FinancialOpening, null, null, Bid.Received)]
    [InlineData(Path.MultiStage, Status.TechnicalEvaluation, 80, null, Bid.Qualified)]
    [InlineData(Path.MultiStage, Status.FinancialOpening, 80, 90, Bid.TechnicallyPassed)]
    [InlineData(Path.MultiStage, Status.FinancialOpening, 80, null, null)]        // فاته التقييم الفني
    [InlineData(Path.Public, Status.Awarded, 80, null, null)]
    [InlineData(Path.Public, Status.Failed, 80, null, null)]
    public void A_withdrawn_offer_returns_only_if_it_missed_no_step(Path path, Status status, int? docs, int? technical, Bid? expected) =>
        Assert.Equal(expected, SupervisionTenderRules.Restored(path, status, docs, technical));

    [Fact]
    public void Announcement_periods_and_closing_steps_follow_the_status()
    {
        var (opens, closes) = (new DateTime(2026, 12, 1, 9, 0, 0), new DateTime(2026, 12, 10, 12, 0, 0));
        Assert.Contains("بعد بدايته", SupervisionTenderRules.PeriodProblem(Path.Public, closes, opens, 0, null));
        Assert.Contains("15 يوم", SupervisionTenderRules.PeriodProblem(Path.Public, opens, closes, 15, null));
        Assert.Null(SupervisionTenderRules.PeriodProblem(Path.Public, opens, closes, 15, "ضرورة"));
        Assert.Null(SupervisionTenderRules.PeriodProblem(Path.Public, opens, closes, 9, null));
        Assert.Null(SupervisionTenderRules.PeriodProblem(Path.Direct, opens, closes, 15, null));

        Assert.Equal([Status.Receiving, Status.DocumentsOpening, Status.TechnicalEvaluation, Status.ObjectionPeriod, Status.FinancialOpening],
            Enum.GetValues<Status>().Where(SupervisionTenderRules.CanFail));
        Assert.Equal([Status.Contracted, Status.Failed, Status.Cancelled], Enum.GetValues<Status>().Where(SupervisionTenderRules.IsClosed));
        Assert.Equal([Status.Failed, Status.Cancelled], Enum.GetValues<Status>().Where(SupervisionTenderRules.CanRetender));
        // التأمين الأولي يبقى محجوزاً للفائز والاحتياط ومن ينافس
        Assert.Equal([Bid.Received, Bid.Qualified, Bid.TechnicallyPassed, Bid.Awarded, Bid.Reserve],
            Enum.GetValues<Bid>().Where(b => SupervisionTenderRules.StillCompeting(Status.Awarded, b)));
        Assert.DoesNotContain(Enum.GetValues<Bid>(), b => SupervisionTenderRules.StillCompeting(Status.Contracted, b));
    }

    [Fact]
    public void Committees_do_not_share_voting_members_and_only_the_organizer_attends_both()
    {
        static SupervisionCommitteeMember Member(int? user, string? name = null, SupervisionCommitteeRole role = SupervisionCommitteeRole.Member) =>
            new() { UserId = user, PersonName = name, Role = role };
        SupervisionCommitteeMember[] technical = [Member(1, role: SupervisionCommitteeRole.Chairman), Member(null, "أحمد إبراهيم"), Member(9, role: SupervisionCommitteeRole.Organizer)];
        Assert.Null(SupervisionTenderDocumentRules.OverlapProblem(technical, [Member(2), Member(9, role: SupervisionCommitteeRole.Organizer)]));
        Assert.NotNull(SupervisionTenderDocumentRules.OverlapProblem(technical, [Member(1)]));
        Assert.Contains("ابراهيم", SupervisionTenderDocumentRules.OverlapProblem(technical, [Member(null, "احمد  ابراهيم")])!.Replace("إ", "ا"));
        Assert.NotNull(SupervisionTenderDocumentRules.DuplicateProblem(technical, [Member(1, role: SupervisionCommitteeRole.Complementary)]));
        Assert.Null(SupervisionTenderDocumentRules.DuplicateProblem(technical, [Member(5, role: SupervisionCommitteeRole.Complementary)]));

        Assert.Equal((Kind.TechnicalOpeningCommittee, Kind.TechnicalOpeningCommittee, Kind.FinancialOpeningCommittee),
            (SupervisionTenderDocumentRules.CommitteeOf(Phase.Documents), SupervisionTenderDocumentRules.CommitteeOf(Phase.Technical), SupervisionTenderDocumentRules.CommitteeOf(Phase.Financial)));
        Assert.Equal([1, 1, 3, 3, 2], new[] { Kind.TechnicalOpeningCommittee, Kind.FinancialOpeningCommittee, Kind.TenderSession, Kind.TenderAward, Kind.AwardNotice }
            .Select(k => SupervisionSigningRules.StepsOf(k).Count));
        Assert.Equal([Kind.TenderSession, Kind.TenderAward], new[] { Kind.TechnicalOpeningCommittee, Kind.TenderSession, Kind.TenderAward, Kind.AwardNotice }
            .Where(SupervisionSigningRules.SignedByMembers));
    }

    [Fact]
    public void A_session_is_held_after_the_deadline_and_within_its_committee_term()
    {
        var closes = new DateTime(2026, 12, 10, 12, 0, 0);
        string? Problem(DateTime held, DateTime? until = null) =>
            SupervisionTenderDocumentRules.HeldAtProblem(held, closes, new DateTime(2026, 12, 1), until, new DateTime(2026, 12, 20, 9, 0, 0));
        Assert.Null(Problem(closes));
        Assert.Contains("قبل نهاية التقديم", Problem(closes.AddMinutes(-1)));
        Assert.Contains("المستقبل", Problem(new DateTime(2026, 12, 20, 9, 1, 0)));
        Assert.Null(Problem(new DateTime(2026, 12, 15, 23, 0, 0), new DateTime(2026, 12, 15)));
        Assert.Contains("انتهاء مدة عمل", Problem(new DateTime(2026, 12, 16), new DateTime(2026, 12, 15)));
        Assert.Contains("قرار تشكيل", SupervisionTenderDocumentRules.HeldAtProblem(closes, closes, closes.AddDays(1), null, closes.AddDays(2)));
    }
}
