using Application.Common;
using Application.DTOs.Request.Identity;
using Application.Features.Roles.Commands.Create;
using Application.Features.Roles.Commands.Update;
using Application.Features.Users.Commands.Create;
using Application.Features.Users.Commands.Update;
using Application.Helper.Profiles;
using Application.Interfaces.Identity;
using AutoMapper;
using Domain.Entities.Identity;
using Domain.Entities.Organization;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.Identity;
using Infrastructure.Persistence.Repositories.Organization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// منع تصعيد الصلاحيات (اختبار الاختراق PT-01، 2026-12-14): رئيس فرع يملك إدارة الأدوار والمستخدمين كان يمنح نفسه
/// أي صلاحية. الآن من ليس مدير النظام لا يمنح ولا يُسند إلا ما يملكه، ولا يعيّن كلمة مرور لمن هو أوسع منه.
/// </summary>
public sealed class PermissionGrantTests : IDisposable
{
    private const int Admin = 1, Head = 2, Employee = 3, OrgUser = 4, InactiveOrgUser = 5;
    private const int SuperAdminRole = 1, HeadRole = 2, EmployeeRole = 3, OrgRole = 4;

    private static readonly string[] HeadPermissions =
        ["CreateRole", "EditRole", "ViewRoles", "CreateUser", "EditUser", "ViewUsers", "ViewVacations"];

    private static readonly string[] OrgPermissions =
        ["ViewOrganizationDashboard", "RevealDevicePasswords", "ViewVacations"];

    private readonly DataContext _db = new(new DbContextOptionsBuilder<DataContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString(), o => o.EnableNullChecks(false)).Options);

    private readonly IMapper _mapper = new MapperConfiguration(c =>
    {
        c.AddProfile<RoleProfile>();
        c.AddProfile<UserProfile>();
    }, NullLoggerFactory.Instance).CreateMapper();

    private readonly Dictionary<string, int> _ids = [];

    public PermissionGrantTests()
    {
        var names = HeadPermissions.Concat(OrgPermissions).Append("DeleteBranch").Distinct().ToList();
        for (var i = 0; i < names.Count; i++)
        {
            _db.Permissions.Add(new Permission { Id = i + 1, Name = names[i] });
            _ids[names[i]] = i + 1;
        }

        _db.Roles.AddRange(
            new Role { Id = SuperAdminRole, Name = "SuperAdmin" },
            new Role { Id = HeadRole, Name = "رئيس فرع" },
            new Role { Id = EmployeeRole, Name = "موظف" },
            new Role { Id = OrgRole, Name = "مسؤول المؤسسة" });
        Grant(HeadRole, HeadPermissions);
        Grant(EmployeeRole, ["ViewVacations"]);
        Grant(OrgRole, OrgPermissions);

        _db.Branches.Add(new Branch { Id = 1, Name = "الفرع" });
        _db.Departments.Add(new Department { Id = 1, Name = "القسم", BranchId = 1 });
        _db.Offices.Add(new Office { Id = 1, Name = "المكتب", DepartmentId = 1 });

        _db.Users.AddRange(
            NewUser(Admin, SuperAdminRole, branch: null),
            NewUser(Head, HeadRole),
            NewUser(Employee, EmployeeRole),
            NewUser(OrgUser, OrgRole),
            NewUser(InactiveOrgUser, OrgRole, active: false));
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    // ─────────── القاعدة نفسها ───────────

    [Fact]
    public void Beyond_lists_only_what_the_granter_lacks()
    {
        var mine = new HashSet<string> { "ViewUsers", "EditUser" };
        Assert.Equal(["RevealDevicePasswords", "ViewReportLog"],
            PermissionGrantRules.Beyond(mine, ["EditUser", "ViewReportLog", "RevealDevicePasswords", "ViewReportLog"]));
        Assert.Empty(PermissionGrantRules.Beyond(mine, ["ViewUsers"]));
    }

    [Fact]
    public void The_message_is_arabic_and_shows_three_permissions_then_a_count()
    {
        var ex = Assert.Throws<UnauthorizedAccessException>(() => PermissionGrantRules.EnsureWithin(
            new HashSet<string>(), ["CreateRole", "EditRole", "EditUser", "ViewUsers", "DeleteUser"], PermissionGrantRules.GrantMessage));
        Assert.StartsWith(PermissionGrantRules.GrantMessage, ex.Message);
        Assert.EndsWith("، و2 غيرها", ex.Message);
        Assert.DoesNotContain("ViewUsers", ex.Message); // الوصف العربي لا الاسم
    }

    // ─────────── الأدوار ───────────

    [Fact]
    public async Task A_branch_head_cannot_create_a_role_with_permissions_he_lacks()
    {
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => CreateRole(Head)
            .Handle(new CreateRoleCommand(new CreateRoleRequestDto { Name = "تصعيد", PermissionIds = Ids("ViewUsers", "RevealDevicePasswords") }), default));
        Assert.StartsWith(PermissionGrantRules.GrantMessage, ex.Message);
        Assert.False(await _db.Roles.AnyAsync(r => r.Name == "تصعيد"));
    }

    [Fact]
    public async Task A_branch_head_may_create_a_role_from_his_own_permissions()
    {
        var role = await CreateRole(Head).Handle(
            new CreateRoleCommand(new CreateRoleRequestDto { Name = "كاتب", PermissionIds = Ids("ViewUsers", "ViewVacations") }), default);
        Assert.Equal(2, role.Permissions.Count);
    }

    [Fact]
    public async Task A_branch_head_cannot_add_permissions_to_his_own_role()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => UpdateRole(Head).Handle(new UpdateRoleCommand(HeadRole,
            new UpdateRoleRequestDto { Name = "رئيس فرع", PermissionIds = Ids([.. HeadPermissions, "ViewOrganizationDashboard"]) }), default));
        Assert.Equal(HeadPermissions.Length, await _db.RolePermissions.CountAsync(rp => rp.RoleId == HeadRole));
    }

    [Fact]
    public async Task Editing_a_role_keeps_permissions_it_already_had_but_checks_added_ones()
    {
        // يحذف ViewVacations ويُبقي ما لا يملكه: مسموح (لا منح جديد)
        await UpdateRole(Head).Handle(new UpdateRoleCommand(OrgRole,
            new UpdateRoleRequestDto { Name = "مسؤول المؤسسة", PermissionIds = Ids("ViewOrganizationDashboard", "RevealDevicePasswords") }), default);
        Assert.Equal(2, await _db.RolePermissions.CountAsync(rp => rp.RoleId == OrgRole));

        // إضافة صلاحية إدارة فروع إليه: مرفوضة
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => UpdateRole(Head).Handle(new UpdateRoleCommand(OrgRole,
            new UpdateRoleRequestDto { Name = "مسؤول المؤسسة", PermissionIds = Ids("ViewOrganizationDashboard", "RevealDevicePasswords", "DeleteBranch") }), default));
        Assert.Equal("لا يمكنك منح صلاحية إدارة الفروع", ex.Message);
    }

    [Fact]
    public async Task The_super_admin_grants_anything()
    {
        await CreateRole(Admin).Handle(new CreateRoleCommand(new CreateRoleRequestDto
        { Name = "كامل", PermissionIds = [.. _ids.Values] }), default);
        Assert.Equal(_ids.Count, await _db.RolePermissions.CountAsync(rp => rp.Role.Name == "كامل"));
    }

    // ─────────── إسناد الدور ───────────

    [Fact]
    public async Task A_branch_head_cannot_give_himself_a_wider_role()
    {
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            UpdateUser(Head).Handle(new UpdateUserCommand(Head, Form(Head, OrgRole)), default));
        Assert.StartsWith(PermissionGrantRules.AssignMessage, ex.Message);
        Assert.Equal(HeadRole, (await _db.Users.AsNoTracking().SingleAsync(u => u.Id == Head)).RoleId);
    }

    [Fact]
    public async Task A_branch_head_cannot_create_a_user_with_a_wider_role()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => CreateUser(Head).Handle(new CreateUserCommand(
            new CreateUserRequestDto { FullName = "حساب وهمي", Email = "x@test", Password = "Abcdef123", RoleId = OrgRole, OfficeId = 1 }), default));
        Assert.False(await _db.Users.AnyAsync(u => u.Email == "x@test"));
    }

    [Fact]
    public async Task A_branch_head_may_assign_a_role_inside_his_permissions()
    {
        var user = await CreateUser(Head).Handle(new CreateUserCommand(
            new CreateUserRequestDto { FullName = "موظف جديد", Email = "new@test", Password = "Abcdef123", RoleId = EmployeeRole, OfficeId = 1 }), default);
        Assert.Equal(EmployeeRole, (await _db.Users.SingleAsync(u => u.Id == user.Id)).RoleId);
    }

    [Fact]
    public async Task Editing_a_wider_user_without_changing_the_role_is_allowed()
    {
        await UpdateUser(Head).Handle(new UpdateUserCommand(OrgUser, Form(OrgUser, OrgRole, name: "اسم جديد")), default);
        Assert.Equal("اسم جديد", (await _db.Users.AsNoTracking().SingleAsync(u => u.Id == OrgUser)).FullName);
    }

    [Fact]
    public async Task The_super_admin_assigns_any_role()
    {
        await UpdateUser(Admin).Handle(new UpdateUserCommand(Employee, Form(Employee, OrgRole)), default);
        Assert.Equal(OrgRole, (await _db.Users.AsNoTracking().SingleAsync(u => u.Id == Employee)).RoleId);
    }

    // ─────────── كلمة المرور ───────────

    [Theory]
    [InlineData(OrgUser, true)]
    [InlineData(InactiveOrgUser, false)] // الحساب المعطَّل لا صلاحيات له في IUserPermissionService، فتُقرأ من دوره
    public async Task A_branch_head_cannot_set_the_password_of_a_wider_user(int target, bool active)
    {
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => UpdateUser(Head).Handle(
            new UpdateUserCommand(target, Form(target, OrgRole, password: "Takeover123", active: active)), default));
        Assert.StartsWith(PermissionGrantRules.PasswordMessage, ex.Message);
    }

    [Fact]
    public async Task A_branch_head_may_set_the_password_of_a_narrower_user()
    {
        var before = (await _db.Users.AsNoTracking().SingleAsync(u => u.Id == Employee)).PasswordHash;
        await UpdateUser(Head).Handle(new UpdateUserCommand(Employee, Form(Employee, EmployeeRole, password: "NewPass123")), default);
        Assert.NotEqual(before, (await _db.Users.AsNoTracking().SingleAsync(u => u.Id == Employee)).PasswordHash);
    }

    // ─────────── أدوات ───────────

    private void Grant(int roleId, IEnumerable<string> names)
    {
        foreach (var name in names)
            _db.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionId = _ids[name] });
    }

    private static User NewUser(int id, int roleId, int? branch = 1, bool active = true) => new()
    {
        Id = id,
        FullName = $"مستخدم {id}",
        Email = $"u{id}@test",
        PasswordHash = "x",
        RoleId = roleId,
        BranchId = branch,
        DepartmentId = branch == null ? null : 1,
        OfficeId = branch == null ? null : 1,
        IsActive = active,
    };

    private List<int> Ids(params string[] names) => [.. names.Select(n => _ids[n])];

    private UpdateUserRequestDto Form(int id, int roleId, string? name = null, string? password = null, bool active = true) => new()
    {
        FullName = name ?? $"مستخدم {id}",
        Email = $"u{id}@test",
        RoleId = roleId,
        OfficeId = 1,
        Password = password,
        IsActive = active,
    };

    private CreateRoleCommandHandler CreateRole(int me) =>
        new(new RoleService(_db), new PermissionService(_db), new RolePermissionService(_db), new FakeCurrentUser(_db, me), new UserPermissionService(_db), _mapper);

    private UpdateRoleCommandHandler UpdateRole(int me) =>
        new(new RoleService(_db), new PermissionService(_db), new RolePermissionService(_db), new FakeCurrentUser(_db, me), new UserPermissionService(_db), _mapper);

    private CreateUserCommandHandler CreateUser(int me) =>
        new(Users(), new BranchService(_db), new DepartmentService(_db), new OfficeService(_db), new RoleService(_db),
            new RolePermissionService(_db), new FakeCurrentUser(_db, me), new UserPermissionService(_db), new PasswordHasher(), _mapper);

    private UpdateUserCommandHandler UpdateUser(int me) =>
        new(Users(), new BranchService(_db), new DepartmentService(_db), new OfficeService(_db), new RoleService(_db),
            new RolePermissionService(_db), new FakeCurrentUser(_db, me), new PasswordHasher(), new UserPermissionService(_db), _mapper);

    private NoRevokeUsers Users() => new(new UserService(_db, new HttpContextAccessor { HttpContext = new DefaultHttpContext() }, new NoLiveSessions()));

    private sealed class FakeCurrentUser(DataContext db, int id) : ICurrentUserService
    {
        public int UserId => id;
        public bool IsAuthenticated => true;
        public Task<User> GetUserAsync() => db.Users.Include(u => u.Role).SingleAsync(u => u.Id == id);
    }

    private sealed class NoLiveSessions : ILiveSessions
    {
        public void CloseUser(int userId) { }
        public void CloseToken(string tokenHash) { }
    }

    /// <summary>قاعدة الذاكرة لا تدعم ExecuteUpdate الذي يُنهي الجلسات؛ ما سواه يمرّ إلى UserService الحقيقي</summary>
    private sealed class NoRevokeUsers(IUserService inner) : IUserService
    {
        public int UserId => inner.UserId;
        public Task<User?> GetByIdAsync(int id) => inner.GetByIdAsync(id);
        public Task<List<User>> GetAllAsync() => inner.GetAllAsync();
        public Task AddAsync(User user) => inner.AddAsync(user);
        public Task UpdateAsync(User user) => inner.UpdateAsync(user);
        public Task<bool> DeleteAsync(User user) => inner.DeleteAsync(user);
        public Task<bool> SaveChangesAsync() => inner.SaveChangesAsync();
        public Task<User?> GetByEmailAsync(string email) => inner.GetByEmailAsync(email);
        public Task<User?> GetWithDetailsAsync(int id) => inner.GetWithDetailsAsync(id);
        public Task<bool> IsEmailUniqueAsync(string email, int? excludeId = null) => inner.IsEmailUniqueAsync(email, excludeId);
        public Task<bool> IsPersonalIdNumberUniqueAsync(string personalIdNumber, int? excludeId = null) => inner.IsPersonalIdNumberUniqueAsync(personalIdNumber, excludeId);
        public Task<List<User>> GetByDepartmentAsync(int departmentId) => inner.GetByDepartmentAsync(departmentId);
        public Task<List<User>> GetByOfficeAsync(int officeId) => inner.GetByOfficeAsync(officeId);
        public Task<List<User>> GetByBranchAsync(int branchId) => inner.GetByBranchAsync(branchId);
        public Task RevokeSessionsAsync(int userId) => Task.CompletedTask;
    }
}
