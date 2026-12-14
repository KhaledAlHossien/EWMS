using Application.Common;
using Application.DTOs.Request.Identity;
using Application.DTOs.Response.Identity;
using Application.Features.SystemSettings.WelcomeMessages;
using Application.Features.SystemSettings.Workday;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using Application.Interfaces.SystemSettings;
using Domain.Entities.Identity;
using Domain.Entities.Notifications;
using Domain.Enums.Notifications;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.Identity
{
    public class AuthService : IAuthService
    {
        private readonly DataContext _context;
        private readonly IJwtService _jwtService;
        private readonly ICurrentUserService _currentUserService;
        private readonly INotificationService _notifications;
        private readonly ILiveSessions _liveSessions;
        private readonly IWelcomeMessageService _welcomeMessages;
        private readonly IWorkdaySettingsService _workdaySettings;

        public AuthService(
            DataContext context,
            IJwtService jwtService,
            ICurrentUserService currentUserService,
            INotificationService notifications,
            ILiveSessions liveSessions,
            IWelcomeMessageService welcomeMessages,
            IWorkdaySettingsService workdaySettings)
        {
            _workdaySettings = workdaySettings;
            _welcomeMessages = welcomeMessages;
            _liveSessions = liveSessions;
            _notifications = notifications;
            _context = context;
            _jwtService = jwtService;
            _currentUserService = currentUserService;
        }

        /// <summary>
        /// الدخول مع الحماية من التخمين (LoginRules): 5 محاولات خاطئة متتالية تقفل الحساب 15 دقيقة (ولو أُدخلت الكلمة
        /// الصحيحة خلالها) ويُشعَر صاحبه؛ الدخول الصحيح يصفّر العدّاد. البريد غير الموجود والكلمة الخاطئة رسالة واحدة.
        /// </summary>
        public async Task<LoginOutcome> LoginAsync(LoginRequest request)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Include(u => u.Branch)
                .FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user == null || !user.IsActive) return LoginOutcome.Invalid;

            var now = DateTime.UtcNow;
            if (user.LockoutUntil > now) return new LoginOutcome(null, user.LockoutUntil);

            // التحقق من كلمة المرور باستخدام BCrypt
            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                user.FailedLoginCount++;
                if (user.FailedLoginCount < LoginRules.MaxFailedAttempts)
                {
                    await _context.SaveChangesAsync();
                    return LoginOutcome.Invalid;
                }
                user.FailedLoginCount = 0;
                user.LockoutUntil = now.AddMinutes(LoginRules.LockoutMinutes);
                await _context.SaveChangesAsync();
                await _notifications.AddAsync(new Notification
                {
                    UserId = user.Id,
                    Title = "محاولات دخول خاطئة على حسابك",
                    Message = $"جرت {LoginRules.MaxFailedAttempts} محاولات دخول خاطئة على حسابك فأُوقف الدخول إليه {LoginRules.LockoutMinutes} دقيقة. إن لم تكن أنت فأبلغ المسؤول عن النظام.",
                    Type = NotificationType.LoginLocked,
                    CreatedAt = now
                });
                return new LoginOutcome(null, user.LockoutUntil);
            }

            user.FailedLoginCount = 0;
            user.LockoutUntil = null;

            // جلب أسماء صلاحيات الدور
            var permissions = await _context.RolePermissions
                .Where(rp => rp.RoleId == user.RoleId)
                .Select(rp => rp.Permission.Name)
                .ToListAsync();

            // توليد التوكن
            var token = _jwtService.GenerateToken(user);
            var expiresAt = _jwtService.GetExpirationDate();

            // حفظ بصمة التوكن في قاعدة البيانات (لإبطاله لاحقاً) — الرمز نفسه لا يُحفظ
            var userToken = new UserToken
            {
                UserId = user.Id,
                TokenHash = TokenHash.Of(token),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = expiresAt,
                IsRevoked = false
            };

            await _context.UserTokens.AddAsync(userToken);
            await _context.SaveChangesAsync();

            // رسالة ترحيبية عشوائية مع كل دخول (إعدادات النظام) — من الفترة Login المطابقة لليوم والموسم، ولا تُحفظ في إشعاراته
            var today = DateTime.Today;
            var welcome = await _welcomeMessages.GetRandomActiveAsync(
                today.DayOfWeek, WorkdayCalendar.IsRamadan(await _workdaySettings.GetAsync(), today));

            return new LoginOutcome(new LoginResponse
            {
                Token = token,
                ExpiresAt = expiresAt,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.Name,
                BranchId = user.BranchId,
                DepartmentId = user.DepartmentId,
                OfficeId = user.OfficeId,
                Permissions = permissions,
                Welcome = welcome == null ? null : WelcomeMessageSupport.ForLogin(welcome, user.FullName)
            }, null);
        }

        public async Task<bool> RegisterAsync(RegisterRequest request)
        {
            // التحقق من عدم وجود البريد
            var exists = await _context.Users.AnyAsync(u => u.Email == request.Email);
            if (exists) return false;
            if (PasswordRules.Problem(request.Password, request.Email) is { } weak)
                throw new InvalidOperationException(weak);

            var branchExists = await _context.Branches.AnyAsync(b => b.Id == request.BranchId);
            var department = await _context.Departments.FirstOrDefaultAsync(d => d.Id == request.DepartmentId);
            var office = await _context.Offices.FirstOrDefaultAsync(o => o.Id == request.OfficeId);
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId);

            if (!branchExists || department == null || office == null || role == null)
                return false;

            if (department.BranchId != request.BranchId)
                return false;

            if (office.DepartmentId != request.DepartmentId)
                return false;

            var me = await _currentUserService.GetUserAsync();
            if (!OrganizationRole.IsSystemAdmin(me))
            {
                if (!OrganizationRole.InBranch(me, request.BranchId))
                    return false;

                if (role.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
                    return false;

                var roleHasBranchManagement = await _context.RolePermissions
                    .Include(rp => rp.Permission)
                    .AnyAsync(rp => rp.RoleId == request.RoleId
                                 && (rp.Permission.Name == "CreateBranch" || rp.Permission.Name == "EditBranch" || rp.Permission.Name == "DeleteBranch"));

                if (roleHasBranchManagement)
                    return false;

                // لا يُسند دوراً فيه صلاحية لا يملكها هو (PT-01، PermissionGrantRules)
                var mine = (await _context.RolePermissions
                    .Where(rp => rp.RoleId == me.RoleId)
                    .Select(rp => rp.Permission.Name)
                    .ToListAsync()).ToHashSet();
                var granted = await _context.RolePermissions
                    .Where(rp => rp.RoleId == request.RoleId)
                    .Select(rp => rp.Permission.Name)
                    .ToListAsync();
                PermissionGrantRules.EnsureWithin(mine, granted, PermissionGrantRules.AssignMessage);
            }

            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                RoleId = request.RoleId,
                DepartmentId = request.DepartmentId,
                OfficeId = request.OfficeId,
                BranchId = request.BranchId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.Users.AddAsync(user);
            return (await _context.SaveChangesAsync()) > 0;
        }

        public async Task<bool> LogoutAsync(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
            var hash = TokenHash.Of(token);
            var userToken = await _context.UserTokens
                .FirstOrDefaultAsync(t => t.TokenHash == hash);

            if (userToken == null) return false;

            userToken.IsRevoked = true;
            var saved = (await _context.SaveChangesAsync()) > 0;
            _liveSessions.CloseToken(hash);
            return saved;
        }
    }
}
