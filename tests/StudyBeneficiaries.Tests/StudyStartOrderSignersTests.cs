using Application.Common;
using Application.Features.CentralStudies;
using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>أمر البدء يوقّعه رئيس الفرع وحده (قرار المستخدم 2026-11-29 — أُلغي توقيع رئيس القسم المختص)</summary>
public class StudyStartOrderSignersTests
{
    private const int Branch = 3;
    private const int CompetentDepartment = 7;

    [Fact]
    public void A_start_order_has_one_signature_row_for_the_branch_head()
    {
        Assert.Equal([StudySignerRole.BranchHead], StudyRules.RequiredSigners(StudyEntityType.StartOrder));
        var row = Assert.Single(StudyRules.BuildApprovalRows(StudyEntityType.StartOrder, 5));
        Assert.Equal((StudySignerRole.BranchHead, 1, 5, StudyDecision.Pending), (row.SignerRole, row.SortOrder, row.StartOrderId, row.Decision));
    }

    [Fact]
    public void The_branch_head_signs_at_once_and_the_competent_department_head_cannot()
    {
        var row = StudyRules.BuildApprovalRows(StudyEntityType.StartOrder, 5).Single();
        row.Id = 1;
        var owner = new ApprovalOwner(StudyEntityType.StartOrder, 5, 1, Branch, CompetentDepartment, true, "PIO-26-0007", 99);

        var head = Viewer(10, departmentId: null, StudyRules.SignPermission(StudySignerRole.BranchHead));
        Assert.True(StudyKit.CanDecide(head, row, [row], owner));

        // رئيس القسم المختص بصلاحية التوقيع القديمة لا سطر له، ولا يوقّع سطر رئيس الفرع
        var competent = Viewer(11, CompetentDepartment, "SignStudyAsCompetentDepartment");
        Assert.False(StudyKit.CanDecide(competent, row, [row], owner));
    }

    [Fact]
    public void The_competent_department_sign_permission_no_longer_exists()
    {
        Assert.DoesNotContain(AppPermissions.All, p => p.Name == "SignStudyAsCompetentDepartment");
        Assert.DoesNotContain("SignStudyAsCompetentDepartment", AppPermissions.AnyOf["AnyStudySign"]);
        var names = AppPermissions.All.Select(p => p.Name).ToHashSet();
        Assert.All(AppPermissions.AnyOf["AnyStudySign"], name => Assert.Contains(name, names));
    }

    private static Viewer Viewer(int id, int? departmentId, params string[] permissions) =>
        new(new User
        {
            Id = id,
            FullName = "موظف " + id,
            Email = $"u{id}@test.local",
            PasswordHash = "x",
            RoleId = 2,
            BranchId = Branch,
            DepartmentId = departmentId,
            Role = new Role { Name = "موظف" }
        },
            permissions.ToHashSet());
}
