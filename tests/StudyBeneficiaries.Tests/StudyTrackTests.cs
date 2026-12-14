using Application.Common;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>مسار فرع الدراسة: المركزية بالدورة الكاملة، والأفرع الجغرافية بالإحالة والتنسيق (2026-11-28)</summary>
public class StudyTrackTests
{
    [Fact]
    public void Central_project_completion_is_signed_by_project_management_then_the_branch_head()
    {
        Assert.Equal([StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            StudyRules.RequiredSigners(StudyEntityType.Project, StudyTrack.Full));
        Assert.Equal(StudyRules.RequiredSigners(StudyEntityType.Project), StudyRules.RequiredSigners(StudyEntityType.Project, StudyTrack.Full));
    }

    [Fact]
    public void Regional_project_handover_is_signed_by_coordination_then_project_management_then_the_branch_head()
    {
        // ضبط الجودة اعتمد خطوته الإلزامية قبلُ فلا يوقّع (2026-12-01)، وإدارة المشاريع توقّع الجغرافي أيضاً (2026-12-05)
        var rows = StudyRules.BuildApprovalRows(StudyEntityType.Project, 9, StudyTrack.Coordination);
        Assert.Equal([StudySignerRole.Coordination, StudySignerRole.ProjectManagement, StudySignerRole.BranchHead], rows.Select(r => r.SignerRole));
        Assert.Equal([1, 2, 3], rows.Select(r => r.SortOrder));
        Assert.Equal([StudySignerRole.ProjectManagement, StudySignerRole.BranchHead],
            StudyRules.RequiredSigners(StudyEntityType.Project, StudyTrack.Full));
        Assert.All(rows, r => Assert.Equal(9, r.ProjectId));
        Assert.Equal("SignStudyAsCoordination", StudyRules.SignPermission(StudySignerRole.Coordination));
        Assert.False(StudyRules.IsDepartmentRole(StudySignerRole.Coordination));
    }

    [Fact]
    public void The_track_only_changes_project_completion_signers()
    {
        foreach (var type in new[] { StudyEntityType.Assignment, StudyEntityType.Response, StudyEntityType.StartOrder,
                     StudyEntityType.DesignApproval, StudyEntityType.DiwanTransaction })
            Assert.Equal(StudyRules.RequiredSigners(type, StudyTrack.Full), StudyRules.RequiredSigners(type, StudyTrack.Coordination));
    }

    [Theory]
    [InlineData(StudyTrack.Full, 9, true)]           // المركزية بلا قيد القسم
    [InlineData(StudyTrack.Coordination, 18, true)]  // موظف التنسيق والارتباط (القسم المتابع)
    [InlineData(StudyTrack.Coordination, 9, false)]  // قسم آخر لا يعبّئ مستندات الفرع الجغرافي
    public void Regional_documents_after_the_assignment_belong_to_its_following_department(StudyTrack track, int viewerDepartment, bool allowed)
    {
        var assignment = new StudyAssignment
        {
            FollowingDepartmentId = 18,
            Request = new StudyRequest { StudyBranch = new StudyBranch { Name = "الوسطى", Code = 3, Track = track } }
        };
        var viewer = new Viewer(new User { BranchId = 1, DepartmentId = viewerDepartment, FullName = "u", Email = "u@example.invalid", PasswordHash = "x", RoleId = 1 },
            new HashSet<string>());

        Assert.Equal(track == StudyTrack.Coordination, StudyRules.IsRegional(assignment.Request));
        Assert.Equal(allowed, StudyRules.RegionalFollowerOk(viewer, assignment));
        if (allowed) StudyRules.EnsureRegionalFollower(viewer, assignment);
        else Assert.Throws<UnauthorizedAccessException>(() => StudyRules.EnsureRegionalFollower(viewer, assignment));
    }

    [Theory]
    [InlineData(StudyDocumentStatus.Approved, true)]
    [InlineData(StudyDocumentStatus.Cancelled, false)]
    public void A_cancelled_regional_project_is_reactivated_only_while_its_request_is_not_cancelled(StudyDocumentStatus requestStatus, bool canReactivate)
    {
        var viewer = new Viewer(new User { BranchId = 1, FullName = "u", Email = "u@example.invalid", PasswordHash = "x", RoleId = 1 },
            new HashSet<string> { StudyPermissions.CancelDocuments });
        var dto = new StudyProjectDto
        {
            Status = (int)StudyProjectStatus.Cancelled,
            BranchId = 1,
            Track = (int)StudyTrack.Coordination,
            StartOrderId = null,
            StartOrderStatus = 0,
            RequestStatus = (int)requestStatus
        };

        StudyProjectSupport.ApplyFlags(dto, viewer, new StudyRules.PlanAccess(true, true));

        Assert.Equal(canReactivate, dto.CanReactivate);
    }
}
