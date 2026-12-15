using Application.Common;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.Organization;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>نوع القسم (2026-12-15): الأسماء، فلتر GetAll، وحماية تغيير نوع قسم التنسيق والارتباط</summary>
public class DepartmentKindsTests
{
    [Fact]
    public void Names_and_the_central_competent_rule()
    {
        Assert.Equal("عام", DepartmentKinds.Name(null));
        Assert.Equal("مركزي جغرافي", DepartmentKinds.Name(DepartmentKind.CentralGeographic));
        Assert.Equal("جغرافي إداري", DepartmentKinds.Name(DepartmentKind.GeographicAdministrative));
        Assert.True(DepartmentKinds.CanBeCentralCompetent(DepartmentKind.CentralAdministrative));
        Assert.All([null, DepartmentKind.Central, DepartmentKind.CentralGeographic, DepartmentKind.Geographic, DepartmentKind.GeographicAdministrative],
            (DepartmentKind? k) => Assert.False(DepartmentKinds.CanBeCentralCompetent(k)));
        Assert.True(DepartmentKinds.IsValid(null));
        Assert.False(DepartmentKinds.IsValid((DepartmentKind)9));
    }

    [Fact]
    public void The_filter_takes_several_kinds_and_zero_for_general()
    {
        Assert.Null(DepartmentKinds.ParseFilter(" "));
        var filter = DepartmentKinds.ParseFilter("2, 3,0");
        Assert.True(DepartmentKinds.Matches(DepartmentKind.CentralAdministrative, filter));
        Assert.True(DepartmentKinds.Matches(DepartmentKind.CentralGeographic, filter));
        Assert.True(DepartmentKinds.Matches(null, filter));
        Assert.False(DepartmentKinds.Matches(DepartmentKind.Central, filter));
        Assert.True(DepartmentKinds.Matches(DepartmentKind.Central, null));
        Assert.Throws<ArgumentException>(() => DepartmentKinds.ParseFilter("2,9"));
        Assert.Throws<ArgumentException>(() => DepartmentKinds.ParseFilter("abc"));
    }

    [Fact]
    public async Task A_coordination_department_follows_a_live_regional_study_until_its_project_ends()
    {
        using var db = new DataContext(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var references = new StudyReferenceService(db);
        db.Departments.Add(new Department { Id = 7, BranchId = 1, Name = "التنسيق والارتباط", Kind = DepartmentKind.CentralGeographic });
        var regional = new StudyBranch { Id = 1, BranchId = 1, Name = "الوسطى", Code = 3, Track = StudyTrack.Coordination };
        var central = new StudyBranch { Id = 2, BranchId = 1, Name = "المركزية", Code = 0, Track = StudyTrack.Full };
        db.StudyRequests.AddRange(
            new StudyRequest { Id = 1, BranchId = 1, StudyBranch = regional, Status = StudyDocumentStatus.Approved },
            new StudyRequest { Id = 2, BranchId = 1, StudyBranch = central, Status = StudyDocumentStatus.Approved });
        db.StudyAssignments.Add(new StudyAssignment { Id = 1, RequestId = 2, FollowingDepartmentId = 7, Status = StudyDocumentStatus.Approved });
        await db.SaveChangesAsync();
        Assert.False(await references.FollowsLiveRegionalStudyAsync(7));   // متابعة دراسة مركزية لا تمنع

        db.StudyAssignments.Add(new StudyAssignment { Id = 2, RequestId = 1, FollowingDepartmentId = 7, Status = StudyDocumentStatus.Approved });
        await db.SaveChangesAsync();
        Assert.True(await references.FollowsLiveRegionalStudyAsync(7));

        db.StudyProjects.Add(new StudyProject { Id = 1, RequestId = 1, BranchId = 1, Status = StudyProjectStatus.Running });
        await db.SaveChangesAsync();
        Assert.True(await references.FollowsLiveRegionalStudyAsync(7));    // المشروع جارٍ

        db.StudyProjects.Single().Status = StudyProjectStatus.Completed;
        await db.SaveChangesAsync();
        Assert.False(await references.FollowsLiveRegionalStudyAsync(7));   // انتهى المشروع
    }
}
