using System.Security.Claims;
using Application.Features.CentralStudies;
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
/// استدراك إشعار «الخطوة التالية» (2026-12-09): مُنح رئيس القسم المتابع صلاحية كتابة الرد بعد اعتماد التكليف فلم يصله شيء.
/// الدورة الدورية تُرسله لمن يصدر المستند التالي الآن، مرة واحدة، بلا من وقّع المستند، ولا شيء بعد صدور التالي.
/// </summary>
public sealed class StudyNextStepCatchUpTests : IDisposable
{
    private const int Head = 31;          // رئيس القسم المتابع (1)
    private const int OtherHead = 32;     // رئيس قسم آخر يملك الصلاحية
    private const int BranchHead = 33;    // وقّع التكليف ويملك الصلاحية في القسم المتابع
    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<CentralStudiesProfile>(), NullLoggerFactory.Instance).CreateMapper();
    private static readonly DateTime Now = new(2026, 12, 9, 12, 0, 0);

    [Fact]
    public async Task A_head_granted_the_permission_later_gets_the_notice_once()
    {
        await SeedAsync(approvedAt: Now.AddHours(-2));
        Assert.Equal(1, await Kit().CatchUpNextStepAsync(Now));

        var note = Assert.Single(await Notices());
        Assert.Equal(Head, note.UserId);
        Assert.Equal("StudyAssignment", note.RelatedEntityType);
        Assert.Equal("دراسة بانتظار إصدار إشعار الرد", note.Title);

        Assert.Equal(0, await Kit().CatchUpNextStepAsync(Now.AddMinutes(10)));   // لا تكرار
    }

    [Fact]
    public async Task Nothing_right_after_approval_nor_after_the_response_exists()
    {
        await SeedAsync(approvedAt: Now.AddMinutes(-1));
        Assert.Equal(0, await Kit().CatchUpNextStepAsync(Now));   // مهلة: إشعار الاعتماد نفسه

        _db.StudyAssignmentResponses.Add(new StudyAssignmentResponse
        {
            Id = 1,
            ResponseNumber = "RSP-26-0001",
            AssignmentId = 1,
            CreatedByUserId = Head,
            Status = StudyDocumentStatus.Draft,
            RowVersion = [1]
        });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        Assert.Equal(0, await Kit().CatchUpNextStepAsync(Now.AddHours(1)));
        Assert.Empty(await Notices());
    }

    [Fact]
    public async Task A_department_added_to_a_project_notifies_its_head_but_not_the_adder()
    {
        await SeedAsync(approvedAt: Now.AddHours(-2));
        _db.Permissions.Add(new Permission { Id = 2, Name = StudyPermissions.AddProjectMember });
        _db.RolePermissions.AddRange(new RolePermission { RoleId = Head, PermissionId = 2 }, new RolePermission { RoleId = BranchHead, PermissionId = 2 },
            new RolePermission { RoleId = OtherHead, PermissionId = 2 });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        // يضيف رئيس الفرع (وهو في القسم 1) القسم 1: يصل لرئيسه وحده، لا لمن أضافه ولا لقسم آخر
        await Kit(BranchHead).NotifyDepartmentAddedAsync(new StudyProject { Id = 7, Code = "0-26-N-222-12", Name = "مبنى" }, 1);
        var note = Assert.Single(await _db.Notifications.Where(n => n.Type == NotificationType.StudyProjectDepartmentAdded).AsNoTracking().ToListAsync());
        Assert.Equal((Head, "StudyProject", 7), (note.UserId, note.RelatedEntityType, note.RelatedEntityId));
    }

    [Fact]
    public async Task A_stage_given_to_a_department_notifies_who_splits_it_into_tasks()
    {
        await SeedAsync(approvedAt: Now.AddHours(-2));
        _db.Permissions.Add(new Permission { Id = 3, Name = "CreateStudyTask" });
        _db.RolePermissions.AddRange(new RolePermission { RoleId = OtherHead, PermissionId = 3 }, new RolePermission { RoleId = BranchHead, PermissionId = 3 });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        // مرحلة للقسم 2: يصل لرئيسه، لا لمن في القسم 1 ولا لمن أضافها
        await Kit(BranchHead).NotifyStageAssignedAsync(new StudyProject { Id = 7, Code = "0-26-N-222-12", Name = "مبنى" },
            new ProjectStage { Name = "التصميم الإنشائي" }, 2);
        var note = Assert.Single(await _db.Notifications.Where(n => n.Type == NotificationType.StudyStageAssigned).AsNoTracking().ToListAsync());
        Assert.Equal((OtherHead, "StudyProject", 7), (note.UserId, note.RelatedEntityType, note.RelatedEntityId));
        Assert.Contains("التصميم الإنشائي", note.Message);
    }

    private Task<List<Notification>> Notices() =>
        _db.Notifications.Where(n => n.Type == NotificationType.StudyNextStepReady).AsNoTracking().ToListAsync();

    private StudyKit Kit(int? user = null)
    {
        // بلا مستخدم حالياً: الدورة تعمل من خدمة الخلفية
        var context = user is int id
            ? new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id.ToString())])) }
            : new DefaultHttpContext();
        var users = new UserService(_db, new HttpContextAccessor { HttpContext = context }, new NoLiveSessions());
        return new StudyKit(users, new UserPermissionService(_db), new StudyActivityLogService(_db),
            new StudyApprovalService(_db), new NotificationService(_db, new SilentPusher()), new StudyRequestService(_db),
            new StudyAssignmentService(_db), new StudyResponseService(_db), new StudyStartOrderService(_db),
            new StudyDiwanTransactionService(_db), null!, null!, _mapper);
    }

    private async Task SeedAsync(DateTime approvedAt)
    {
        _db.Branches.Add(new Branch { Id = 1, Name = "الدراسات" });
        _db.Departments.AddRange(new Department { Id = 1, BranchId = 1, Name = "المعماري" }, new Department { Id = 2, BranchId = 1, Name = "الإنشائي" });
        _db.Permissions.Add(new Permission { Id = 1, Name = "CreateStudyResponse" });
        AddUser(Head, 1);
        AddUser(OtherHead, 2);
        AddUser(BranchHead, 1);
        _db.StudyBranches.Add(new StudyBranch { Id = 1, BranchId = 1, Code = 0, Name = "المركزية", Track = StudyTrack.Full, IsActive = true });
        _db.StudyRequests.Add(new StudyRequest
        {
            Id = 1,
            BranchId = 1,
            StudyBranchId = 1,
            CreatedByUserId = BranchHead,
            Status = StudyDocumentStatus.Approved,
            MainBeneficiary = "محافظة دمشق",
            RequestNumber = "222",
            CreatedAt = approvedAt
        });
        _db.StudyAssignments.Add(new StudyAssignment
        {
            Id = 1,
            RequestId = 1,
            FollowingDepartmentId = 1,
            CreatedByUserId = BranchHead,
            Status = StudyDocumentStatus.Approved,
            AssignmentNumber = "IPA-26-0020",
            CreatedAt = approvedAt.AddHours(-1),
            UpdatedAt = approvedAt
        });
        _db.StudyApprovals.Add(new StudyApproval
        {
            AssignmentId = 1,
            SignerRole = StudySignerRole.BranchHead,
            SortOrder = 1,
            Decision = StudyDecision.Approved,
            SignerUserId = BranchHead,
            DecidedAt = approvedAt
        });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
    }

    private void AddUser(int id, int departmentId)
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
        _db.RolePermissions.Add(new RolePermission { RoleId = id, PermissionId = 1 });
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
