using System.Security.Claims;
using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Approvals.Commands.Decide;
using Application.Features.CentralStudies.Responses;
using Application.Features.CentralStudies.Responses.Commands.Submit;
using Application.Features.CentralStudies.Responses.Commands.UpdatePlanning;
using Application.Features.CentralStudies.Responses.Commands.UpdatePlanningOfficeDays;
using Application.Helper.Profiles;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using AutoMapper;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Identity;
using Domain.Entities.Notifications;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.Notifications;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Infrastructure.Persistence.Repositories.Identity;
using Infrastructure.Persistence.Repositories.Notifications;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// إشعار الرد: كل طرف يكتب جزءه قبل أن يوقّع (2026-12-03). القسم المتابع: مساحة الموقع ومبنى بتفاصيله وسعره، قبل الإرسال وقبل توقيعه؛
/// التخطيط: المدة واختصاص في الكوادر قبل توقيعه. «غير متاح» لا يُشترط معها شيء. الرفض متاح دائماً.
/// </summary>
public sealed class StudyResponsePartsTests : IDisposable
{
    private const int Following = 21;
    private const int Planner = 22;
    private const int Head = 23;
    private const int Office = 24;
    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<CentralStudiesProfile>(), NullLoggerFactory.Instance).CreateMapper();

    [Fact]
    public void An_empty_response_lists_what_each_part_still_needs()
    {
        var response = new StudyAssignmentResponse { Recommendation = StudyRecommendation.Accept };
        Assert.Equal(2, StudyResponseParts.FollowingMissing(response).Count);
        Assert.Equal(2, StudyResponseParts.PlanningMissing(response).Count);
        Assert.StartsWith("أكمل جزء القسم المتابع", StudyResponseParts.BlockedApproval(response, StudySignerRole.FollowingDepartment));
        Assert.StartsWith("أكمل جزء التخطيط", StudyResponseParts.BlockedApproval(response, StudySignerRole.PlanningAndProjects));
        // رئيس الفرع يوقّع أخيراً فيعتمد الرد قبل الديوان (2026-12-10): يُفحص عنده الجزآن
        Assert.StartsWith("إشعار الرد ناقص", StudyResponseParts.BlockedApproval(response, StudySignerRole.BranchHead));
    }

    [Fact]
    public void Not_available_needs_neither_part()
    {
        var response = new StudyAssignmentResponse { Recommendation = StudyRecommendation.NotAvailable };
        Assert.Empty(StudyResponseParts.FollowingMissing(response));
        Assert.Empty(StudyResponseParts.PlanningMissing(response));
        Assert.Null(StudyResponseParts.BlockedApproval(response, StudySignerRole.PlanningAndProjects));
        Assert.Null(StudyResponseParts.BlockedApproval(response, StudySignerRole.BranchHead));
    }

    [Fact]
    public void A_building_without_a_price_and_staff_with_zero_count_are_still_missing()
    {
        var response = Complete(new StudyAssignmentResponse { Recommendation = StudyRecommendation.Modify });
        Assert.Empty(StudyResponseParts.FollowingMissing(response));
        Assert.Empty(StudyResponseParts.PlanningMissing(response));

        response.CostItems[0].UnitPrice = 0;
        response.StaffEstimates[0].StaffCount = 0;
        Assert.Equal(["سعر المتر المربع لكل مبنى"], StudyResponseParts.FollowingMissing(response));
        Assert.Single(StudyResponseParts.PlanningMissing(response));

        // التخطيط يوقّع أخيراً فيعتمد الرد: لا يعتمده وجزء القسم المتابع ناقص
        response.StaffEstimates[0].StaffCount = 3;
        Assert.Contains("ارفض الرد", StudyResponseParts.BlockedApproval(response, StudySignerRole.PlanningAndProjects));
        Assert.Contains("ارفضه", StudyResponseParts.BlockedApproval(response, StudySignerRole.BranchHead));
        response.CostItems[0].UnitPrice = 80;
        Assert.Null(StudyResponseParts.BlockedApproval(response, StudySignerRole.BranchHead));
    }

    [Fact]
    public async Task Each_party_writes_its_part_before_it_signs()
    {
        await SeedAsync(StudyRecommendation.Accept);

        // القسم المتابع لا يرسل رداً بلا موقع ولا مبانٍ
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => Submit());
        Assert.Contains("مساحة الموقع العام", refused.Message);
        var draft = await Detail(Following);
        Assert.Equal(2, draft.FollowingPartMissing.Count);

        await FillFollowingPartAsync();
        var submitted = await Submit();
        Assert.Empty(submitted.FollowingPartMissing);
        Assert.Equal(2, submitted.PlanningPartMissing.Count);
        var rows = await Rows();
        await Decide(Following, rows[0].Id, StudyDecision.Approved);

        // دور التخطيط: الزر ظاهر مع سبب المنع، والاعتماد مرفوض حتى يكتب جزءه
        var pending = await Detail(Planner);
        Assert.True(pending.CanEditPlanningPart);
        var planningRow = pending.Approvals.Single(a => a.SignerRole == (int)StudySignerRole.PlanningAndProjects);
        Assert.True(planningRow.CanDecide);
        Assert.StartsWith("أكمل جزء التخطيط", planningRow.BlockedReason);
        var blocked = await Assert.ThrowsAsync<InvalidOperationException>(() => Decide(Planner, rows[1].Id, StudyDecision.Approved));
        Assert.Contains("المدة اللازمة", blocked.Message);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Decide(Planner, rows[1].Id, StudyDecision.ApprovedWithNotes));
        Assert.Equal(StudyDocumentStatus.PendingApproval, (await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync()).Status);

        // يكتب جزءه (الحفظ يقبل الناقص، التوقيع لا) ثم يوقّع ← ينتقل إلى رئيس الفرع
        await UpdatePlanning(new StudyResponsePlanningFormDto { RequiredDays = 45 });
        await Assert.ThrowsAsync<InvalidOperationException>(() => Decide(Planner, rows[1].Id, StudyDecision.Approved));
        await UpdatePlanning(new StudyResponsePlanningFormDto
        {
            RequiredDays = 45,
            StaffEstimates = [new ResponseStaffFormDto { DisciplineId = 1, StaffCount = 2 }]
        });
        var ready = await Detail(Planner);
        Assert.Empty(ready.PlanningPartMissing);
        Assert.Null(ready.Approvals.Single(a => a.CanDecide).BlockedReason);
        await Decide(Planner, rows[1].Id, StudyDecision.Approved);
        Assert.Equal(StudyDocumentStatus.PendingApproval, (await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync()).Status);
        Assert.False((await Detail(Planner)).CanEditPlanningPart);

        // رئيس الفرع يوقّع أخيراً ← يُعتمد الرد ويصبح جاهزاً للديوان
        var atHead = await Detail(Head);
        var headRow = atHead.Approvals.Single(a => a.SignerRole == (int)StudySignerRole.BranchHead);
        Assert.True(headRow.CanDecide);
        Assert.Null(headRow.BlockedReason);
        Assert.Contains(_db.Notifications, n => n.UserId == Head && n.Type == NotificationType.StudyApprovalRequested);
        await Decide(Head, rows[2].Id, StudyDecision.Approved);
        Assert.Equal(StudyDocumentStatus.Approved, (await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task The_branch_head_rejection_returns_the_response_to_the_following_department()
    {
        await SeedAsync(StudyRecommendation.NotAvailable);
        await Submit();
        var rows = await Rows();
        Assert.Equal([StudySignerRole.FollowingDepartment, StudySignerRole.PlanningAndProjects, StudySignerRole.BranchHead],
            rows.Select(r => r.SignerRole).ToArray());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Decide(Head, rows[2].Id, StudyDecision.Approved));   // ليس دوره بعد
        await Decide(Following, rows[0].Id, StudyDecision.Approved);
        await Decide(Planner, rows[1].Id, StudyDecision.Approved);
        await Decide(Head, rows[2].Id, StudyDecision.Rejected);
        Assert.Equal(StudyDocumentStatus.Rejected, (await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task The_planning_office_sets_its_own_duration_in_the_planning_window()
    {
        await SeedAsync(StudyRecommendation.NotAvailable);
        await Assert.ThrowsAsync<InvalidOperationException>(() => SetOfficeDays(Office, 30));   // مسودة: ليس دوره
        await Submit();
        Assert.False((await Detail(Office)).CanEditPlanningOfficeDays);
        await Assert.ThrowsAsync<InvalidOperationException>(() => SetOfficeDays(Office, 30));   // قبل توقيع القسم المتابع
        var rows = await Rows();
        await Decide(Following, rows[0].Id, StudyDecision.Approved);

        // صلاحيتان منفصلتان: مكتب التخطيط يضع مدته، ولا يعدّل جزء التخطيط؛ والتخطيط لا يضع مدة المكتب
        var atOffice = await Detail(Office);
        Assert.True(atOffice.CanEditPlanningOfficeDays);
        Assert.False(atOffice.CanEditPlanningPart);
        Assert.False((await Detail(Planner)).CanEditPlanningOfficeDays);
        await Assert.ThrowsAsync<InvalidOperationException>(() => SetOfficeDays(Planner, 30));

        await SetOfficeDays(Office, 30);
        var saved = await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync();
        Assert.Equal(30, saved.PlanningOfficeDays);
        Assert.Null(saved.RequiredDays);   // حقل منفصل عن مدة جزء التخطيط
        await UpdatePlanning(new StudyResponsePlanningFormDto { RequiredDays = 45 });
        Assert.Equal(30, (await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync()).PlanningOfficeDays);
        Assert.Equal(30, (await Detail(Planner)).PlanningOfficeDays);

        // بعد توقيع التخطيط تُقفل
        await Decide(Planner, rows[1].Id, StudyDecision.Approved);
        Assert.False((await Detail(Office)).CanEditPlanningOfficeDays);
        await Assert.ThrowsAsync<InvalidOperationException>(() => SetOfficeDays(Office, 20));
    }

    [Fact]
    public async Task Rejecting_needs_no_part()
    {
        await SeedAsync(StudyRecommendation.Accept);
        await FillFollowingPartAsync();
        await Submit();
        var rows = await Rows();
        await Decide(Following, rows[0].Id, StudyDecision.Approved);
        await Decide(Planner, rows[1].Id, StudyDecision.Rejected);
        Assert.Equal(StudyDocumentStatus.Rejected, (await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task A_not_available_response_is_sent_and_signed_without_the_parts()
    {
        await SeedAsync(StudyRecommendation.NotAvailable);
        await Submit();
        var rows = await Rows();
        await Decide(Following, rows[0].Id, StudyDecision.Approved);
        await Decide(Planner, rows[1].Id, StudyDecision.Approved);
        await Decide(Head, rows[2].Id, StudyDecision.Approved);
        Assert.Equal(StudyDocumentStatus.Approved, (await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync()).Status);
    }

    // ════════════════════ أدوات ════════════════════

    private static StudyAssignmentResponse Complete(StudyAssignmentResponse response)
    {
        response.SiteArea = 1500;
        response.RequiredDays = 30;
        response.Buildings = [new ResponseBuilding { BuildingType = StudyBuildingType.NewConstruction, BuildingCount = 1, BuildingsArea = 200,
            Details = [new ResponseBuildingDetail { BuildingType = StudyBuildingType.NewConstruction, SortOrder = 1, Code = "M1", Function = "مدرسة", Area = 200 }] }];
        response.CostItems = [new ResponseCostItem { SortOrder = 1, Description = "إنشاء جديد — M1 — مدرسة", Unit = "م²", Quantity = 200, UnitPrice = 80 }];
        response.StaffEstimates = [new ResponseStaffEstimate { DisciplineId = 1, StaffCount = 2 }];
        return response;
    }

    /// <summary>جزء القسم المتابع كما يحفظه نموذج الرد (الموقع، المبنى، بند تكلفته)</summary>
    private async Task FillFollowingPartAsync()
    {
        var response = await _db.StudyAssignmentResponses.Include(r => r.Buildings).Include(r => r.CostItems).SingleAsync();
        response.SiteArea = 1500;
        response.Buildings.Add(new ResponseBuilding
        {
            BuildingType = StudyBuildingType.NewConstruction,
            BuildingCount = 1,
            BuildingsArea = 200,
            Details = [new ResponseBuildingDetail { BuildingType = StudyBuildingType.NewConstruction, SortOrder = 1, Code = "M1", Function = "مدرسة", Area = 200 }]
        });
        response.CostItems.Add(new ResponseCostItem { SortOrder = 1, Description = "إنشاء جديد — M1 — مدرسة", Unit = "م²", Quantity = 200, UnitPrice = 80 });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
    }

    private async Task<StudyResponseDto> Submit()
    {
        var kit = KitOf(Following);
        try { return await new SubmitStudyResponseCommandHandler(new StudyResponseService(_db), kit, Support(Following, kit)).Handle(new(1), default); }
        finally { _db.ChangeTracker.Clear(); }
    }

    private async Task UpdatePlanning(StudyResponsePlanningFormDto dto)
    {
        var kit = KitOf(Planner);
        try
        {
            dto.RowVersion = (await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync()).RowVersion;
            await new UpdateStudyResponsePlanningCommandHandler(new StudyResponseService(_db), new StudyLookupService(_db), new StudyApprovalService(_db), kit, Support(Planner, kit))
                .Handle(new(1, dto), default);
        }
        finally { _db.ChangeTracker.Clear(); }
    }

    private async Task SetOfficeDays(int user, int? days)
    {
        var kit = KitOf(user);
        try
        {
            var dto = new StudyResponsePlanningOfficeDaysFormDto
            {
                PlanningOfficeDays = days,
                RowVersion = (await _db.StudyAssignmentResponses.AsNoTracking().SingleAsync()).RowVersion
            };
            await new UpdateStudyResponsePlanningOfficeDaysCommandHandler(new StudyResponseService(_db), new StudyApprovalService(_db), kit, Support(user, kit))
                .Handle(new(1, dto), default);
        }
        finally { _db.ChangeTracker.Clear(); }
    }

    private async Task Decide(int user, int approvalId, StudyDecision decision)
    {
        var kit = KitOf(user);
        try
        {
            await new DecideStudyApprovalCommandHandler(TestDecider.Of(_db, kit), kit)
                .Handle(new(approvalId, new StudyDecisionDto { Decision = (int)decision, Note = decision == StudyDecision.Approved ? null : "ملاحظة" }), default);
        }
        finally { _db.ChangeTracker.Clear(); }
    }

    private async Task<StudyResponseDto> Detail(int user)
    {
        var kit = KitOf(user);
        try { return await Support(user, kit).DetailAsync(1, await kit.ViewerAsync()); }
        finally { _db.ChangeTracker.Clear(); }
    }

    private async Task<List<StudyApproval>> Rows() =>
        await _db.StudyApprovals.Where(a => a.ResponseId == 1).OrderBy(a => a.SortOrder).AsNoTracking().ToListAsync();

    private StudyResponseSupport Support(int user, StudyKit kit) =>
        new(new StudyResponseService(_db), Viewer(user).Users, new StudyApprovalService(_db), kit);

    private StudyKit KitOf(int user) => Viewer(user).Kit;

    private (StudyKit Kit, UserService Users) Viewer(int id)
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id.ToString())])) };
        var users = new UserService(_db, new HttpContextAccessor { HttpContext = context }, new NoLiveSessions());
        return (new StudyKit(users, new UserPermissionService(_db), new StudyActivityLogService(_db),
            new StudyApprovalService(_db), new NotificationService(_db, new SilentPusher()), new StudyRequestService(_db),
            new StudyAssignmentService(_db), new StudyResponseService(_db), new StudyStartOrderService(_db),
            new StudyDiwanTransactionService(_db), null!, null!, _mapper), users);
    }

    private async Task SeedAsync(StudyRecommendation recommendation)
    {
        _db.Branches.Add(new Branch { Id = 1, Name = "الدراسات" });
        _db.Departments.AddRange(new Department { Id = 1, BranchId = 1, Name = "القسم المتابع" }, new Department { Id = 2, BranchId = 1, Name = "التخطيط" });
        _db.EngineeringDisciplines.Add(new EngineeringDiscipline { Id = 1, Name = "مدني", IsActive = true });
        string[] names = [StudyPermissions.EditResponse, "SignStudyAsFollowingDepartment", StudyPermissions.EditResponsePlanning, StudyPermissions.SignAsPlanning,
            StudyPermissions.SignAsBranchHead, StudyPermissions.SetPlanningOfficeDays];
        _db.Permissions.AddRange(names.Select((name, i) => new Permission { Id = i + 1, Name = name }));
        AddUser(Following, 1, [1, 2]);
        AddUser(Planner, 2, [3, 4]);
        AddUser(Head, 2, [5]);
        AddUser(Office, 2, [6]);
        _db.StudyBranches.Add(new StudyBranch { Id = 1, BranchId = 1, Code = 0, Name = "المركزية", Track = StudyTrack.Full, IsActive = true });
        _db.StudyRequests.Add(new StudyRequest { Id = 1, BranchId = 1, StudyBranchId = 1, CreatedByUserId = Following, Status = StudyDocumentStatus.Approved, MainBeneficiary = "جهة" });
        _db.StudyAssignments.Add(new StudyAssignment { Id = 1, RequestId = 1, FollowingDepartmentId = 1, CreatedByUserId = Planner, Status = StudyDocumentStatus.Approved, AssignmentNumber = "IPA-26-0001" });
        _db.StudyAssignmentResponses.Add(new StudyAssignmentResponse
        {
            Id = 1,
            ResponseNumber = "RSP-26-0001",
            AssignmentId = 1,
            ResponseDate = new DateTime(2026, 12, 3),
            CreatedByUserId = Following,
            Status = StudyDocumentStatus.Draft,
            Recommendation = recommendation,
            RowVersion = [1]
        });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
    }

    private void AddUser(int id, int departmentId, int[] permissions)
    {
        _db.Roles.Add(new Role { Id = id, Name = $"Role-{id}" });
        _db.Users.Add(new User
        {
            Id = id,
            RoleId = id,
            BranchId = 1,
            DepartmentId = departmentId,
            FullName = $"User {id}",
            Email = $"user{id}@test.invalid",
            PasswordHash = "test",
            IsActive = true
        });
        _db.RolePermissions.AddRange(permissions.Select(p => new RolePermission { RoleId = id, PermissionId = p }));
    }

    public void Dispose() => _db.Dispose();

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
