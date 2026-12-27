using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Findings;
using Application.Features.EngineeringSupervision.Findings.Queries.GetAll;
using Application.Features.EngineeringSupervision.Findings.Queries.GetById;
using Application.Features.EngineeringSupervision.Visits;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>سجل الملاحظات: حالتها من متابعاتها بترتيب زياراتها، وتأخرها، وقائمتها</summary>
public sealed class SupervisionFindingTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 26, 10, 0, 0);
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static SupervisionFindingFollowUp FollowUp(int documentId, int day, SupervisionFollowUpResult result, DateTime? due = null) => new()
    {
        DocumentId = documentId,
        Document = new SupervisionDocument { Id = documentId, Visit = new SupervisionVisit { VisitedAt = Now.AddDays(day) } },
        Result = result,
        DueDate = due
    };

    [Fact]
    public void The_status_follows_the_visits_in_their_order()
    {
        var finding = new SupervisionFinding { Status = SupervisionFindingStatus.Open, FirstDueDate = Now.Date.AddDays(-9) };
        SupervisionFindingRules.Refresh(finding, Now);
        Assert.Equal((Now.Date.AddDays(-9), Now), (finding.DueDate, finding.UpdatedAt));

        // الإغلاق المدخل أولاً، ثم متابعة أقدم منه أُدخلت متأخرة: تبقى مغلقة، ويؤخذ آخر موعد كُتب
        finding.OverdueNotifiedAt = Now;
        finding.FollowUps.Add(FollowUp(7, -2, SupervisionFollowUpResult.Closed));
        finding.FollowUps.Add(FollowUp(5, -6, SupervisionFollowUpResult.Continues, Now.Date.AddDays(-3)));
        SupervisionFindingRules.Refresh(finding, Now);
        Assert.Equal((SupervisionFindingStatus.Closed, 7, Now.Date.AddDays(-3), null), (finding.Status, finding.ClosedInDocumentId, finding.DueDate, finding.OverdueNotifiedAt));

        // بلا تغيير لا يتبدّل وقت التنبيه
        finding.OverdueNotifiedAt = Now;
        SupervisionFindingRules.Refresh(finding, Now.AddDays(1));
        Assert.Equal((Now, Now), (finding.OverdueNotifiedAt, finding.UpdatedAt));

        finding.FollowUps.RemoveAll(f => f.DocumentId == 7);
        SupervisionFindingRules.Refresh(finding, Now);
        Assert.Equal((SupervisionFindingStatus.Open, null, null), (finding.Status, finding.ClosedInDocumentId, finding.OverdueNotifiedAt));
        Assert.True(SupervisionFindingRules.IsOverdue(finding.Status, finding.DueDate, Now));
        Assert.False(SupervisionFindingRules.IsOverdue(finding.Status, Now, Now));   // يوم الموعد ليس تأخراً
        Assert.False(SupervisionFindingRules.IsOverdue(SupervisionFindingStatus.Closed, finding.DueDate, Now));
        Assert.False(SupervisionFindingRules.IsOverdue(finding.Status, null, Now));
    }

    [Theory]
    [InlineData(SupervisionDocumentStatus.Draft, false, 1, SupervisionVisitState.Planned)]
    [InlineData(SupervisionDocumentStatus.Draft, false, -1, SupervisionVisitState.AwaitingResults)]
    [InlineData(SupervisionDocumentStatus.Draft, true, -1, SupervisionVisitState.AwaitingArchive)]
    [InlineData(SupervisionDocumentStatus.Archived, true, -1, SupervisionVisitState.Archived)]
    [InlineData(SupervisionDocumentStatus.Cancelled, false, 1, SupervisionVisitState.Cancelled)]
    public void The_visit_state(SupervisionDocumentStatus status, bool entered, int plannedInDays, SupervisionVisitState expected) =>
        Assert.Equal(expected, SupervisionVisitRules.StateOf(status, entered ? Now : null, Now.AddDays(plannedInDays), Now));

    [Fact]
    public void A_visit_registered_after_it_happened_has_its_own_entry_days()
    {
        Assert.True(SupervisionVisitRules.ResultsOverdue(Now.AddDays(-3), Now.AddDays(-9), 3, Now));
        Assert.False(SupervisionVisitRules.ResultsOverdue(Now.AddDays(-2), Now.AddDays(-9), 3, Now));
        Assert.False(SupervisionVisitRules.ResultsOverdue(Now.AddDays(-30), Now.AddHours(-1), 3, Now));   // سُجّلت اليوم وقد تمت قبل شهر
    }

    [Fact]
    public async Task The_register_filters_and_sorts_by_due_date()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 40);
        var visit = await _w.Visited(contract.Id, Day(-20),
        [
            Finding("تشقق في الجدار", Day(-3)), Finding("تسرب", Day(6), SupervisionFindingPriority.Urgent), Finding("بلا موعد"),
            Finding("أُغلقت", Day(-9)), Finding("الأقدم موعداً", Day(-15))
        ]);
        await _w.Visited(contract.Id, Day(-10), followUps: [Closes(visit.Findings[3].Id)]);
        async Task<List<int>> Listed(Action<SupervisionFindingFilterDto> filter, int user = Head)
        {
            var form = new SupervisionFindingFilterDto();
            filter(form);
            return (await _w.As(user, new GetSupervisionFindingsQuery(form))).Items.Select(f => f.RefNumber).ToList();
        }

        Assert.Equal([5, 1, 2, 3, 4], await Listed(_ => { }));   // المفتوحة بترتيب مواعيدها، ثم ما لا موعد له، ثم المغلقة
        Assert.Equal([5, 1], await Listed(f => f.Overdue = true));
        Assert.Equal([2], await Listed(f => f.Priority = 1));
        Assert.Equal([4], await Listed(f => f.Status = 2));
        Assert.Equal([1], await Listed(f => f.Search = "الجدار"));
        Assert.Equal([5, 1, 2, 3, 4], await Listed(f => (f.ProjectId, f.ContractId) = (project.Id, contract.Id)));
        Assert.Empty(await Listed(_ => { }, Stranger));

        var overdue = await _w.As(Follower, new GetSupervisionFindingByIdQuery(visit.Findings[0].Id));
        Assert.Equal((true, 3, "عادية", "مفتوحة", contract.Number, visit.Document.Number), (overdue.IsOverdue, overdue.OverdueDays, overdue.PriorityName, overdue.StatusName,
            overdue.ContractNumber, overdue.OpenedInNumber));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionFindingByIdQuery(visit.Findings[0].Id)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.As(Head, new GetSupervisionFindingByIdQuery(999)));
    }
}
