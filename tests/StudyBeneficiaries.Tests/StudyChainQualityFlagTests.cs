using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// عقدة «ضبط الجودة» في خط خطوات السلسلة (StudyChainDto): «أعاده ضبط الجودة» فقط حين تكون آخر إعادة بعد آخر إحالة.
/// سبب الإعادة لا يُمسح (سجلّ في صفحة المشروع)، فرفض الإنجاز بعد جولة أُعيدت ثم اعتُمدت ليس إعادةً من الجودة (إصلاح 2026-12-03).
/// </summary>
public sealed class StudyChainQualityFlagTests : IDisposable
{
    private static readonly DateTime Referred1 = new(2026, 12, 1, 9, 0, 0);
    private static readonly DateTime Returned1 = new(2026, 12, 1, 11, 0, 0);
    private static readonly DateTime Referred2 = new(2026, 12, 2, 9, 0, 0);

    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Never_referred_is_not_returned()
    {
        var chain = await ChainAsync(StudyQualityPhase.Execution, referredAt: null, returnedAt: null, reason: null);

        Assert.Equal((int)StudyQualityPhase.Execution, chain.ProjectQualityPhase);
        Assert.False(chain.ProjectQualityReturned);
    }

    [Fact]
    public async Task Returned_by_quality_and_not_yet_re_referred_is_returned()
    {
        var chain = await ChainAsync(StudyQualityPhase.Execution, Referred1, Returned1, "صحّحوا المخطط");

        Assert.True(chain.ProjectQualityReturned);
    }

    [Fact]
    public async Task Re_referred_after_a_return_is_not_returned()
    {
        var chain = await ChainAsync(StudyQualityPhase.QualityControl, Referred2, Returned1, "صحّحوا المخطط");

        Assert.Equal((int)StudyQualityPhase.QualityControl, chain.ProjectQualityPhase);
        Assert.False(chain.ProjectQualityReturned);
    }

    // الحالة التي كانت تظهر خطأً «أعاده ضبط الجودة»: أُعيد ثم أُحيل واعتُمد، ثم رُفض الإنجاز فعاد إلى الخطوة 1
    [Fact]
    public async Task Completion_rejected_after_an_earlier_return_is_not_returned()
    {
        var chain = await ChainAsync(StudyQualityPhase.Execution, Referred2, Returned1, "صحّحوا المخطط");

        Assert.Equal((int)StudyQualityPhase.Execution, chain.ProjectQualityPhase);
        Assert.False(chain.ProjectQualityReturned);
    }

    [Fact]
    public async Task Request_without_a_project_has_no_quality_step()
    {
        var request = new StudyRequest { BranchId = 1, StudyBranch = new StudyBranch { Name = "المركزية", Code = 0, Track = StudyTrack.Full } };
        _db.StudyRequests.Add(request);
        await _db.SaveChangesAsync();

        var chain = await new StudyRequestService(_db).GetChainAsync(request.Id);

        Assert.Null(chain.ProjectVersion);
        Assert.Null(chain.ProjectQualityPhase);
        Assert.False(chain.ProjectQualityReturned);
    }

    private async Task<Application.DTOs.Response.CentralStudies.StudyChainDto> ChainAsync(
        StudyQualityPhase phase, DateTime? referredAt, DateTime? returnedAt, string? reason)
    {
        var request = new StudyRequest { BranchId = 1, StudyBranch = new StudyBranch { Name = "المركزية", Code = 0, Track = StudyTrack.Full } };
        request.Project = new StudyProject
        {
            BranchId = 1,
            Code = "0-26-N-1-1",
            ManagerUserId = 1,
            Status = StudyProjectStatus.Running,
            QualityPhase = phase,
            QualityReferredAt = referredAt,
            QualityReturnedAt = returnedAt,
            QualityReturnReason = reason
        };
        _db.StudyRequests.Add(request);
        await _db.SaveChangesAsync();
        return await new StudyRequestService(_db).GetChainAsync(request.Id);
    }
}
