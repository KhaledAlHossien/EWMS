using Application.Features.Dashboard;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Organization;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.Dashboard;
using Microsoft.EntityFrameworkCore;
using Xunit;
using P = Domain.Enums.CentralStudiesBranch.StudyProjectStatus;
using S = Domain.Enums.CentralStudiesBranch.StudyDocumentStatus;

namespace StudyBeneficiaries.Tests;

/// <summary>لوحة مؤشرات الدراسات: مرحلة كل دراسة، وحدّ الفرع، والكلفة التقديرية بالليرة</summary>
public sealed class StudyDashboardTests : IDisposable
{
    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    public void Dispose() => _db.Dispose();

    [Theory]
    [InlineData(S.Approved, null, null, null, null, null, StudyDashboardStage.AwaitingAssignment)]
    [InlineData(S.Approved, S.Draft, null, null, null, null, StudyDashboardStage.AwaitingAssignment)]
    [InlineData(S.Approved, S.Approved, null, null, null, null, StudyDashboardStage.Assigned)]
    [InlineData(S.Approved, S.Approved, S.PendingApproval, null, null, null, StudyDashboardStage.Assigned)]
    [InlineData(S.Approved, S.Approved, S.Approved, null, null, null, StudyDashboardStage.Responded)]
    [InlineData(S.Approved, S.Approved, S.Approved, S.PendingApproval, null, null, StudyDashboardStage.Responded)]
    [InlineData(S.Approved, S.Approved, S.Approved, S.Approved, S.Draft, null, StudyDashboardStage.Responded)]
    // الديوان طلب تعديل الرد: الرد لم يعد معتمداً لكن معاملة الديوان مفتوحة
    [InlineData(S.Approved, S.Approved, S.Rejected, S.Rejected, null, null, StudyDashboardStage.Responded)]
    [InlineData(S.Approved, S.Approved, S.PendingApproval, S.Draft, null, null, StudyDashboardStage.Responded)]
    [InlineData(S.Approved, S.Approved, S.Approved, S.Approved, S.Approved, null, StudyDashboardStage.StartOrdered)]
    [InlineData(S.Approved, S.Approved, S.Approved, S.Approved, S.Approved, P.Suspended, StudyDashboardStage.StartOrdered)]
    [InlineData(S.Approved, null, null, null, null, P.Running, StudyDashboardStage.StartOrdered)]
    [InlineData(S.Approved, S.Approved, S.Approved, S.Approved, S.Approved, P.Completed, StudyDashboardStage.Delivered)]
    [InlineData(S.Cancelled, null, null, null, null, null, StudyDashboardStage.Cancelled)]
    [InlineData(S.Approved, S.Cancelled, null, null, null, null, StudyDashboardStage.Cancelled)]
    [InlineData(S.Approved, S.Approved, S.Approved, S.Cancelled, null, null, StudyDashboardStage.Cancelled)]
    [InlineData(S.Approved, S.Approved, S.Approved, S.Approved, S.Cancelled, null, StudyDashboardStage.Cancelled)]
    [InlineData(S.Approved, S.Approved, S.Approved, S.Approved, S.Approved, P.Cancelled, StudyDashboardStage.Cancelled)]
    public void Stage_of_a_study(S request, S? assignment, S? response, S? diwan, S? order, P? project, StudyDashboardStage expected)
        => Assert.Equal(expected, StudyDashboardStages.Of(request, assignment, response, diwan, order, project));

    [Fact]
    public async Task Counts_costs_and_branch_limit()
    {
        var branch = new Branch { Name = "فرع الدراسات" };
        var other = new Branch { Name = "فرع آخر" };
        var central = new StudyBranch { Branch = branch, Name = "المركزية", Code = 0, IsActive = true };
        var north = new StudyBranch { Branch = branch, Name = "الشمالية", Code = 1, IsActive = true };
        var stopped = new StudyBranch { Branch = branch, Name = "موقوف بلا دراسات", Code = 2, IsActive = false };
        var foreign = new StudyBranch { Branch = other, Name = "المركزية", Code = 0, IsActive = true };
        _db.AddRange(central, north, stopped, foreign);

        Add(central, S.Draft);                                          // مسودة: ليست دراسة
        Add(central, S.Approved);                                       // بانتظار التكليف
        Add(central, S.Approved, Response(usd: false, rate: null));     // 2×100×3 = 600
        Add(central, S.Approved, Response(usd: true, rate: 10));        // 600×10 = 6000
        Add(central, S.Approved, Response(usd: true, rate: null));      // لا تدخل في المجموع
        Add(central, S.Cancelled, Response(usd: false, rate: null));    // ملغاة: بلا كلفة
        Add(foreign, S.Approved);
        await _db.SaveChangesAsync();

        var dto = await new DashboardService(_db, null!).GetStudiesAsync(branch.Id, default);

        Assert.Equal("فرع الدراسات", dto.BranchName);
        Assert.Equal(5, dto.Total);
        Assert.Equal((1, 3, 1), (dto.Counts.AwaitingAssignment, dto.Counts.Responded, dto.Counts.Cancelled));
        Assert.Equal(["المركزية", "الشمالية"], dto.ByStudyBranch.Select(b => b.Name));
        Assert.Equal(6600m, dto.ByStudyBranch[0].EstimatedCostSyp);
        Assert.Equal(1, dto.ByStudyBranch[0].UnconvertedCostCount);
        Assert.Equal(0, dto.ByStudyBranch[1].Total);

        var all = await new DashboardService(_db, null!).GetStudiesAsync(null, default);
        Assert.Equal(("كل المؤسسة", 6), (all.BranchName, all.Total));
        Assert.Contains("المركزية — فرع آخر", all.ByStudyBranch.Select(b => b.Name));

        var none = await new DashboardService(_db, null!).GetStudiesAsync(0, default);
        Assert.Equal(0, none.Total);
        Assert.Empty(none.ByStudyBranch);
    }

    private static StudyAssignmentResponse Response(bool usd, decimal? rate) => new()
    {
        Status = S.Approved,
        CostsInUsd = usd,
        UsdToSypRate = rate,
        CostItems = [new() { Quantity = 2, UnitPrice = 100, Repetitions = 3 }]
    };

    private void Add(StudyBranch studyBranch, S status, StudyAssignmentResponse? response = null) =>
        _db.StudyRequests.Add(new StudyRequest
        {
            Branch = studyBranch.Branch,
            StudyBranch = studyBranch,
            Status = status,
            Assignment = response == null ? null : new StudyAssignment { Status = S.Approved, Response = response }
        });
}
