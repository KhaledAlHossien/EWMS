using System.Text;
using Application.Features.CentralStudies;
using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.Notifications;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// متابعة المشروع (2026-12-15): حامل FollowStudyProjects في فرع المشروع (إدارة المشاريع) يُشعَر بكل محطة حتى التسليم،
/// إلا ما نفّذه بنفسه أو ما وصله عنه إشعار آخر في الطلب نفسه.
/// </summary>
public sealed partial class StudyScheduleStepTests
{
    private List<Domain.Entities.Notifications.Notification> Progress(int user) =>
        _db.Notifications.Where(n => n.UserId == user && n.Type == NotificationType.StudyProjectProgress).OrderBy(n => n.Id).ToList();

    [Fact]
    public async Task The_follower_is_told_of_every_step_from_the_schedule_to_the_handover()
    {
        AddDrawings();
        SetPhase(StudyQualityPhase.QualityApproved);

        await Upload(Planner, StudyScheduleFileKind.Pdf, "plan.pdf", Pdf);
        Assert.Empty(Progress(Follower));   // رفع ملف قبل التأكيد ليس محطة
        await Submit(Planner);
        await ApproveSchedule(Designer);
        await ApproveSchedule(ManagementSigner);
        await ApproveSchedule(BranchHead);
        await ConfirmArchive(Archivist);
        await ConfirmHandover(DiwanClerk);

        var notes = Progress(Follower);
        Assert.Equal(
            ["رُفع الجدول الزمني لتنفيذ المشروع", "توقيع على الجدول الزمني لتنفيذ المشروع", "توقيع على الجدول الزمني لتنفيذ المشروع",
             "اكتملت تواقيع الجدول الزمني لتنفيذ المشروع", "طُبعت مخططات مشروع وأُرشفت", "سُلِّم مشروع دراسات"],
            notes.Select(n => n.Title));
        Assert.All(notes, n => Assert.Equal(("StudyProject", (int?)Project), (n.RelatedEntityType, n.RelatedEntityId)));
        Assert.All(notes, n => Assert.StartsWith("P1 — تأهيل مدرسة: ", n.Message));
        Assert.Contains("بصفة إدارة التصميم", notes[1].Message);
        // من لا يملك الصلاحية لا تصله المتابعة
        Assert.Empty(Progress(Architect));
    }

    [Fact]
    public async Task A_returned_schedule_is_reported_with_its_reason()
    {
        SetPhase(StudyQualityPhase.QualityApproved);
        await Upload(Planner, StudyScheduleFileKind.Pdf, "plan.pdf", Pdf);
        await Submit(Planner);
        await ReturnSchedule(Designer, "ينقص مسار المرحلة الثانية");

        var returned = Progress(Follower).Last();
        Assert.Equal("أُعيد الجدول الزمني لتنفيذ المشروع", returned.Title);
        Assert.Contains("ينقص مسار المرحلة الثانية", returned.Message);
    }

    [Fact]
    public async Task A_follower_gets_one_notice_per_step_and_none_for_his_own_action()
    {
        // موقّع إدارة المشاريع متابع أيضاً
        _db.RolePermissions.Add(new RolePermission
        {
            RoleId = ManagementSigner,
            PermissionId = _db.Permissions.Single(p => p.Name == StudyPermissions.FollowProjects).Id
        });
        _db.SaveChanges();
        SetPhase(StudyQualityPhase.QualityApproved);
        await Upload(Planner, StudyScheduleFileKind.Pdf, "plan.pdf", Pdf);

        await Submit(Planner);
        Assert.Single(_db.Notifications.Where(n => n.UserId == ManagementSigner));          // المتابعة وحدها
        await ApproveSchedule(Designer);
        // دوره في التوقيع: إشعار «بانتظار توقيعك» وحده، لا متابعة للحدث نفسه
        Assert.Equal([NotificationType.StudyProjectProgress, NotificationType.StudyApprovalRequested],
            _db.Notifications.Where(n => n.UserId == ManagementSigner).OrderBy(n => n.Id).Select(n => n.Type));
        await ApproveSchedule(ManagementSigner);   // توقيعه هو: لا يُشعَر به
        Assert.Equal(2, _db.Notifications.Count(n => n.UserId == ManagementSigner));
        await ApproveSchedule(BranchHead);
        Assert.Equal("اكتملت تواقيع الجدول الزمني لتنفيذ المشروع", Progress(ManagementSigner).Last().Title);
    }
}
