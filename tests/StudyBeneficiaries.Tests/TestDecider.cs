using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Approvals;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.QualityReports;
using Application.Features.CentralStudies.Schedules;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Infrastructure.Persistence.Repositories.Identity;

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
            Schedule(db, kit));

    public static StudyApprovalDecider Of(DataContext db, StudyKit kit) =>
        new(new StudyApprovalService(db), new UserSignatureService(db), new StudyResponseService(db), kit, Schedule(db, kit), Quality(db, kit), Creator(db, kit));

    public static StudyProjectCreator Creator(DataContext db, StudyKit kit) =>
        new(new StudyProjectService(db), new StudyStartOrderService(db), new StudyAssignmentService(db), new StudyDiwanTransactionService(db), kit,
            new StudyProjectSupport(new StudyProjectService(db), new StudyStageService(db), kit, new StudyQualityReportSupport(new StudyProjectService(db), kit)));
}
