using Application.Features.CentralStudies;
using Domain.Enums.Notifications;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>متابعة المشروع (2026-12-15): المراحل وخطوة الجودة تصل متابع إدارة المشاريع، في المسارين</summary>
public sealed partial class StudyProjectPlanTests
{
    private List<string> FollowerTitles(int projectId) =>
        _db.Notifications.Where(n => n.UserId == Follower && n.Type == NotificationType.StudyProjectProgress && n.RelatedEntityId == projectId)
            .OrderBy(n => n.Id).Select(n => n.Title).ToList();

    [Fact]
    public async Task The_follower_is_told_of_stages_and_the_quality_step()
    {
        var work = await Create(ProjectManagement, CentralProject, "المخططات المعمارية", Architecture);
        var added = _db.Notifications.Single(n => n.UserId == Follower);
        Assert.Equal("مرحلة جديدة في مشروع دراسات", added.Title);
        Assert.Contains("القسم المسؤول: المعماري", added.Message);

        await Close(ProjectManagement, work.Id);
        Assert.Contains("تقدّم المشروع 100٪", _db.Notifications.Where(n => n.UserId == Follower).OrderBy(n => n.Id).Last().Message);

        await Refer(ProjectManagement, CentralProject);
        var check = await Create(QualityHead, CentralProject, "تدقيق المخططات");
        await Return(QualityHead, CentralProject, "تنقص جداول الكميات");
        Assert.Contains("تنقص جداول الكميات", _db.Notifications.Where(n => n.UserId == Follower).OrderBy(n => n.Id).Last().Message);
        var fix = await Create(ProjectManagement, CentralProject, "جداول الكميات");
        await Close(ProjectManagement, fix.Id);
        await Refer(ProjectManagement, CentralProject);
        await Close(QualityHead, check.Id);
        await UploadReport(QualityHead, ReportTask(CentralProject).Id);
        await Close(QualityHead, ReportStage(CentralProject).Id);
        await Approve(QualityHead, CentralProject);
        await BranchHeadApprove(BranchHead, CentralProject);

        Assert.Equal(
            ["مرحلة جديدة في مشروع دراسات", "أُنجزت مرحلة في مشروع دراسات", "أُحيل مشروع إلى ضبط الجودة", "مرحلة ضبط جودة جديدة في مشروع",
             "أعاد ضبط الجودة المشروع إلى الأقسام", "مرحلة جديدة في مشروع دراسات", "أُنجزت مرحلة في مشروع دراسات", "أُحيل مشروع إلى ضبط الجودة",
             "أُنجزت مرحلة في مشروع دراسات", "رُفع تقرير ضبط الجودة", "أُنجزت مرحلة في مشروع دراسات", "اعتمد ضبط الجودة المشروع",
             "وقّع رئيس الفرع اعتماد ضبط الجودة"],
            FollowerTitles(CentralProject));
    }

    [Fact]
    public async Task The_follower_follows_regional_projects_too()
    {
        await Create(CoordinationHead, RegionalProject, "استلام المخططات");
        Assert.Equal(["مرحلة جديدة في مشروع دراسات"], FollowerTitles(RegionalProject));
    }
}
