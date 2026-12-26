using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Approvals;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.QualityReports;
using Application.Features.CentralStudies.Schedules;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using Domain.Entities.Notifications;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Infrastructure.Persistence.Repositories.EngineeringSupervision;
using Infrastructure.Persistence.Repositories.Identity;
using Infrastructure.Persistence.Repositories.Notifications;
using Microsoft.AspNetCore.Http;

namespace StudyBeneficiaries.Tests;

/// <summary>قرار سطور التوقيع كما يبنيه حقن التبعيات (StudyApprovalDecider وما يحتاجه)</summary>
internal static class TestDecider
{
    public static StudyScheduleSupport Schedule(DataContext db, StudyKit kit) =>
        new(new StudyApprovalService(db), new StudyProjectService(db), kit,
            new StudyProjectSupport(new StudyProjectService(db), new StudyStageService(db), kit, new StudyQualityReportSupport(new StudyProjectService(db), kit)));

    public static StudyQualityApprovalSupport Quality(DataContext db, StudyKit kit) =>
        new(new StudyApprovalService(db), new StudyProjectService(db), new UserSignatureService(db), kit,
            new StudyProjectSupport(new StudyProjectService(db), new StudyStageService(db), kit, new StudyQualityReportSupport(new StudyProjectService(db), kit)),
            Schedule(db, kit), Supervision(db));

    /// <summary>إشعارات فرع الإشراف التي تستدعيها معالجات تسليم الدراسة وإعادة فتحها</summary>
    public static SupervisionStudyNotices Supervision(DataContext db)
    {
        var users = new UserService(db, new HttpContextAccessor(), new NoLiveSessions());
        var notifications = new NotificationService(db, new SilentPusher());
        var permissions = new UserPermissionService(db);
        return new(new SupervisionProjectService(db), new SupervisionStudyService(db), permissions, notifications,
            new SupervisionKit(users, permissions, new SupervisionActivityLogService(db), new SupervisionSettingsService(db), notifications));
    }

    public static StudyApprovalDecider Of(DataContext db, StudyKit kit) =>
        new(new StudyApprovalService(db), new UserSignatureService(db), new StudyResponseService(db), kit, Schedule(db, kit), Quality(db, kit), Creator(db, kit));

    public static StudyProjectCreator Creator(DataContext db, StudyKit kit) =>
        new(new StudyProjectService(db), new StudyStartOrderService(db), new StudyAssignmentService(db), new StudyDiwanTransactionService(db), kit,
            new StudyProjectSupport(new StudyProjectService(db), new StudyStageService(db), kit, new StudyQualityReportSupport(new StudyProjectService(db), kit)));

    private sealed class NoLiveSessions : ILiveSessions
    {
        public void CloseUser(int userId) { }
        public void CloseToken(string tokenHash) { }
    }

    private sealed class SilentPusher : INotificationPusher
    {
        public Task PushAsync(IReadOnlyCollection<Notification> notifications) => Task.CompletedTask;
    }
}
