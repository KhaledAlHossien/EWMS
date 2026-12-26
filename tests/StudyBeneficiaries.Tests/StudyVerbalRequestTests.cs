using System.Security.Claims;
using Application.DTOs.Request.CentralStudies;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Requests;
using Application.Features.CentralStudies.Requests.Commands.SetOfficialNumber;
using Application.Helper.Profiles;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using AutoMapper;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Identity;
using Domain.Entities.Notifications;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;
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
/// الطلب الشفهي (قرار المستخدم 2026-11-29): رقمه XXX ويدخل به في كود المشروع، ثم يُسجَّل الرقم الرسمي
/// فيُستبدل في الطلب وفي كود التكليف والمشروع.
/// </summary>
public sealed class StudyVerbalRequestTests : IDisposable
{
    private const int Clerk = 31;
    private const int Branch = 7;
    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<CentralStudiesProfile>(), NullLoggerFactory.Instance).CreateMapper();

    public StudyVerbalRequestTests()
    {
        _db.Branches.Add(new Branch { Id = Branch, Name = "الدراسات" });
        _db.Departments.Add(new Department { Id = 70, BranchId = Branch, Name = "القسم المتابع" });
        _db.StudyBranches.AddRange(
            new StudyBranch { Id = 1, BranchId = Branch, Code = 0, Name = "المركزية", Track = StudyTrack.Full, IsActive = true },
            new StudyBranch { Id = 2, BranchId = Branch, Code = 3, Name = "الوسطى", Track = StudyTrack.Coordination, IsActive = true });
        _db.Permissions.Add(new Permission { Id = 1, Name = "EditStudyRequest" });
        _db.Roles.Add(new Role { Id = Clerk, Name = "ديوان الدراسات" });
        _db.RolePermissions.Add(new RolePermission { RoleId = Clerk, PermissionId = 1 });
        _db.Users.Add(new User
        {
            Id = Clerk,
            RoleId = Clerk,
            BranchId = Branch,
            FullName = "موظف الديوان",
            Email = "clerk@test.invalid",
            PasswordHash = "test",
            IsActive = true
        });
        _db.SaveChanges();
    }

    // ─────────── النموذج والرقم المؤقت ───────────

    [Fact]
    public void A_verbal_request_needs_no_number_and_is_saved_as_XXX()
    {
        var dto = Form(isVerbal: true, number: "");
        Assert.True(new StudyRequestFormValidator().Validate(dto).IsValid);

        var entity = _mapper.Map<StudyRequest>(Form(isVerbal: true, number: "رقم أُرسل خطأً"));
        StudyRequestSupport.Normalize(entity);
        Assert.Equal(StudyRules.VerbalRequestNumber, entity.RequestNumber);
        Assert.True(entity.IsVerbal);
    }

    [Fact]
    public void A_new_verbal_request_is_no_longer_accepted()
    {
        var errors = new Application.Features.CentralStudies.Requests.Commands.Create.CreateStudyRequestCommandValidator()
            .Validate(new Application.Features.CentralStudies.Requests.Commands.Create.CreateStudyRequestCommand(Form(isVerbal: true, number: ""))).Errors;
        Assert.Contains(errors, e => e.ErrorMessage == StudyRequestSupport.VerbalClosed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("XXX")]
    [InlineData(" xxx ")]
    [InlineData("12#4")]
    public void An_official_number_is_required_and_cannot_be_the_placeholder(string number)
    {
        Assert.Contains(new StudyRequestFormValidator().Validate(Form(isVerbal: false, number)).Errors,
            e => e.PropertyName == nameof(StudyRequestFormDto.RequestNumber));
        Assert.False(new SetStudyRequestOfficialNumberCommandValidator()
            .Validate(new SetStudyRequestOfficialNumberCommand(1, new StudyRequestOfficialNumberDto { RequestNumber = number })).IsValid);
    }

    // ─────────── كود المشروع ───────────

    [Theory]
    [InlineData(StudyWorkType.Construction, "0-26-N-XXX-77", "0-26-N-15/ب-77")]
    [InlineData(StudyWorkType.ConstructionAndMaintenanceAndRestoration, "0-25-RN-XXX-أ-9", "0-25-RN-15/ب-أ-9")]   // السنة من الكود
    [InlineData(StudyWorkType.Construction, "مكتوب-يدوياً", null)]
    [InlineData(StudyWorkType.Construction, "0-26-R-XXX-77", null)]      // نوع عمل آخر = ليس مولّداً من هذا الطلب
    [InlineData(StudyWorkType.Construction, "0-26-N-XXX-", null)]        // بلا رقم أرشيف
    [InlineData(StudyWorkType.Construction, null, null)]
    public void Only_the_request_number_segment_of_a_generated_code_changes(StudyWorkType work, string? code, string? expected)
    {
        var request = new StudyRequest { RequestNumber = "XXX", WorkType = work, StudyBranch = new StudyBranch { Code = 0 } };
        Assert.Equal(expected, StudyRules.CodeWithRequestNumber(request, code, "15/ب"));
    }

    // ─────────── تسجيل الرقم الرسمي ───────────

    [Fact]
    public async Task Verbal_requests_share_XXX_and_official_numbers_stay_unique()
    {
        await AddRequestAsync(1, verbal: true);
        await AddRequestAsync(2, verbal: true);
        await AddRequestAsync(3, verbal: false, number: "100/د");
        var service = new StudyRequestService(_db);
        Assert.False(await service.NumberExistsAsync(StudyRules.VerbalRequestNumber));
        Assert.True(await service.NumberExistsAsync("100/د"));
        Assert.True((await Support().ToDtoAsync(1)).CanSetOfficialNumber);
        Assert.False((await Support().ToDtoAsync(3)).CanSetOfficialNumber);
    }

    [Fact]
    public async Task The_official_number_replaces_XXX_in_the_request_assignment_and_project()
    {
        var request = await AddRequestAsync(1, verbal: true);
        _db.StudyAssignments.Add(new StudyAssignment
        {
            Id = 1,
            RequestId = 1,
            FollowingDepartmentId = 70,
            CreatedByUserId = Clerk,
            AssignmentNumber = "IPA-26-0001",
            AssignmentDate = new DateTime(2026, 11, 20),
            ProjectCode = "0-26-N-XXX-77",
            ScopeSummary = "نطاق",
            Status = StudyDocumentStatus.Approved,
            CreatedAt = DateTime.Now
        });
        _db.StudyProjects.Add(Project(1, 1, "0-26-N-XXX-77"));
        await _db.SaveChangesAsync();

        var dto = await Handler().Handle(Command(1, " 15/ب "), CancellationToken.None);

        Assert.Equal("15/ب", dto.RequestNumber);
        Assert.False(dto.IsVerbal);
        Assert.False(dto.CanSetOfficialNumber);
        _db.ChangeTracker.Clear();
        Assert.Equal("0-26-N-15/ب-77", (await _db.StudyAssignments.SingleAsync()).ProjectCode);
        Assert.Equal("0-26-N-15/ب-77", (await _db.StudyProjects.SingleAsync()).Code);
        var log = await _db.StudyActivityLogs.SingleAsync(l => l.RequestId == request.Id);
        Assert.Contains("15/ب", log.Title);
        Assert.Contains("0-26-N-XXX-77", log.Details);

        // مرة ثانية: الطلب لم يعد شفهياً
        var again = await Assert.ThrowsAsync<InvalidOperationException>(() => Handler().Handle(Command(1, "16/ب"), CancellationToken.None));
        Assert.Contains("ليس شفهياً", again.Message);
    }

    [Fact]
    public async Task A_regional_project_code_follows_the_official_number_and_a_manual_code_stays()
    {
        await AddRequestAsync(1, verbal: true, studyBranchId: 2, work: StudyWorkType.MaintenanceAndRestoration);
        _db.StudyProjects.Add(Project(1, 1, "3-26-R-XXX-12"));
        await AddRequestAsync(2, verbal: true);
        _db.StudyProjects.Add(Project(2, 2, "كود-يدوي"));
        await _db.SaveChangesAsync();

        await Handler().Handle(Command(1, "200"), CancellationToken.None);
        await Handler().Handle(Command(2, "201"), CancellationToken.None);

        _db.ChangeTracker.Clear();
        Assert.Equal("3-26-R-200-12", (await _db.StudyProjects.SingleAsync(p => p.Id == 1)).Code);
        Assert.Equal("كود-يدوي", (await _db.StudyProjects.SingleAsync(p => p.Id == 2)).Code);
    }

    [Fact]
    public async Task A_used_number_a_used_code_or_a_cancelled_request_is_refused()
    {
        await AddRequestAsync(1, verbal: true);
        await AddRequestAsync(2, verbal: false, number: "100/د");
        var duplicate = await Assert.ThrowsAsync<InvalidOperationException>(() => Handler().Handle(Command(1, "100/د"), CancellationToken.None));
        Assert.Contains("مستخدم في طلب آخر", duplicate.Message);

        // كود المشروع الجديد يطابق كود دراسة أخرى
        _db.StudyProjects.Add(Project(1, 1, "0-26-N-XXX-77"));
        _db.StudyProjects.Add(Project(2, 2, "0-26-N-300-77"));
        await _db.SaveChangesAsync();
        var code = await Assert.ThrowsAsync<InvalidOperationException>(() => Handler().Handle(Command(1, "300"), CancellationToken.None));
        Assert.Contains("0-26-N-300-77", code.Message);

        await AddRequestAsync(3, verbal: true, status: StudyDocumentStatus.Cancelled);
        var cancelled = await Assert.ThrowsAsync<InvalidOperationException>(() => Handler().Handle(Command(3, "400"), CancellationToken.None));
        Assert.Contains("ملغى", cancelled.Message);

        _db.ChangeTracker.Clear();
        Assert.True((await _db.StudyRequests.SingleAsync(r => r.Id == 1)).IsVerbal);
    }

    // ─────────── أدوات ───────────

    private async Task<StudyRequest> AddRequestAsync(int id, bool verbal, string? number = null, int studyBranchId = 1,
        StudyWorkType work = StudyWorkType.Construction, StudyDocumentStatus status = StudyDocumentStatus.Approved)
    {
        var request = new StudyRequest
        {
            Id = id,
            BranchId = Branch,
            StudyBranchId = studyBranchId,
            CreatedByUserId = Clerk,
            IsVerbal = verbal,
            RequestNumber = verbal ? StudyRules.VerbalRequestNumber : number!,
            RequestDate = new DateTime(2026, 11, 18),
            Urgency = StudyUrgency.Normal,
            WorkType = work,
            MainBeneficiary = "الجهة",
            GovernorateCode = "SY02",
            Status = status,
            CreatedAt = DateTime.Now
        };
        _db.StudyRequests.Add(request);
        await _db.SaveChangesAsync();
        return request;
    }

    private static StudyProject Project(int id, int requestId, string code) => new()
    {
        Id = id,
        RequestId = requestId,
        BranchId = Branch,
        ManagerUserId = Clerk,
        CreatedByUserId = Clerk,
        Code = code,
        Name = "مشروع " + id,
        Status = StudyProjectStatus.Running,
        CreatedAt = DateTime.Now
    };

    private static StudyRequestFormDto Form(bool isVerbal, string number) => new()
    {
        IsVerbal = isVerbal,
        RequestNumber = number,
        RequestDate = new DateTime(2026, 11, 18),
        Urgency = 2,
        WorkType = 1,
        MainBeneficiaryId = 7,
        GovernorateCode = "SY02",
        StudyBranchId = 1
    };

    private static SetStudyRequestOfficialNumberCommand Command(int id, string number) =>
        new(id, new StudyRequestOfficialNumberDto { RequestNumber = number });

    private SetStudyRequestOfficialNumberCommandHandler Handler()
    {
        var kit = Kit();
        return new(new StudyRequestService(_db), kit, new StudyRequestSupport(new StudyRequestService(_db), null!, kit, null!));
    }

    private SupportProbe Support() => new(this);

    private sealed class SupportProbe(StudyVerbalRequestTests test)
    {
        public async Task<Application.DTOs.Response.CentralStudies.StudyRequestDto> ToDtoAsync(int id)
        {
            var kit = test.Kit();
            var support = new StudyRequestSupport(new StudyRequestService(test._db), null!, kit, null!);
            return await support.ToDtoAsync((await new StudyRequestService(test._db).GetByIdAsync(id))!, await kit.ViewerAsync());
        }
    }

    private StudyKit Kit()
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, Clerk.ToString())])) };
        var users = new UserService(_db, new HttpContextAccessor { HttpContext = context }, new NoLiveSessions());
        return new StudyKit(users, new UserPermissionService(_db), new StudyActivityLogService(_db), new StudyApprovalService(_db),
            new NotificationService(_db, new SilentPusher()), new StudyRequestService(_db), new StudyAssignmentService(_db),
            new StudyResponseService(_db), new StudyStartOrderService(_db), new StudyDiwanTransactionService(_db), null!, null!, _mapper);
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
