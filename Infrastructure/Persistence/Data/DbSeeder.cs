using Application.Common;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Features.EngineeringSupervision.TenderSessions;
using Domain.Entities.Identity;
using Domain.Entities.Maintenance;
using Domain.Entities.Vacations;
using Domain.Enums.DeviceInventory;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Maintenance;
using Domain.Enums.Vacations;
using Infrastructure.Persistence.Repositories.EngineeringSupervision;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(DataContext context, IConfiguration configuration, ILogger logger)
        {
            // ==================== 1. الأدوار ====================
            // الدور العام الوحيد هو SuperAdmin. كل منصب آخر ينشأ من صفحة الأدوار
            // والدور قالب صلاحيات فقط بلا وحدة؛ موقع الموظف (فرع/قسم/مكتب) يُضبط في نموذج المستخدم.
            var roleNames = new[] { "SuperAdmin" };
            foreach (var roleName in roleNames)
            {
                if (!await context.Roles.AnyAsync(r => r.Name == roleName))
                {
                    await context.Roles.AddAsync(new Role { Name = roleName });
                }
            }

            await context.SaveChangesAsync();

            // ==================== 2. الهيكل التنظيمي ====================
            // لا يُبذر أي فرع أو قسم أو مكتب: الهيكل يبنيه مدير النظام من الواجهة، ولا شيء في النظام
            // يفترض وجود وحدة بعينها — ما يتحكم بالوصول هو الصلاحية وحدودها (قسمي/فرعي/المؤسسة).

            // ==================== 4. أنواع الإجازات ====================
            if (!await context.VacationType.AnyAsync())
            {
                await context.VacationType.AddRangeAsync(
                    new VacationType
                    {
                        Name = "إجازة مدفوعة الأجر",
                        Description = "إجازة مدفوعة الأجر، يحق للموظف إجازتين كل شهر",
                        IsPaid = true   // ✅ يخضع للحد الشهري
                    },
                    new VacationType
                    {
                        Name = "إجازة غير مدفوعة الأجر",
                        Description = "إجازة غير مدفوعة الأجر يتم خصمها على الموظف",
                        IsPaid = false  // ❌ غير مدفوعة دائماً
                    },
                    new VacationType
                    {
                        Name = "إجازة مرضية",
                        Description = "إجازة تمنح للموظف في الحالات المرضية",
                        IsPaid = true   // ✅ مدفوعة (حسب الحد)
                    },
                    new VacationType
                    {
                        Name = "إجازة مكافأة عمل إضافي",
                        Description = "إجازة تمنح للموظف عند العمل الإضافي",
                        IsPaid = true   // ✅ مدفوعة
                    }
                );
                await context.SaveChangesAsync();
            }

            // ==================== 4.1 حالات طلب الصيانة (مرة واحدة فقط — بعدها تُدار من الواجهة) ====================
            if (!await context.MaintenanceRequestStatuses.AnyAsync())
            {
                await context.MaintenanceRequestStatuses.AddRangeAsync(
                    new MaintenanceRequestStatus { Name = "جديد", Color = "#3B82F6", Stage = MaintenanceStage.New },
                    new MaintenanceRequestStatus { Name = "قيد الصيانة", Color = "#F59E0B", Stage = MaintenanceStage.InProgress },
                    new MaintenanceRequestStatus { Name = "تم الإصلاح", Color = "#10B981", Stage = MaintenanceStage.Ready },
                    new MaintenanceRequestStatus { Name = "تم التسليم", Color = "#6B7280", Stage = MaintenanceStage.Delivered },
                    new MaintenanceRequestStatus { Name = "غير قابل للإصلاح", Color = "#EF4444", Stage = MaintenanceStage.NotRepairable }
                );
                await context.SaveChangesAsync();
            }

            // ==================== 5. الصلاحيات ====================
            // القائمة كلها في Application/Common/AppPermissions (المصدر الوحيد) — الـ seeder يضيف الناقص فقط
            var permissions = AppPermissions.All
                .Select(p => new Permission { Name = p.Name, Description = p.Description });

            foreach (var permission in permissions)
            {
                if (!await context.Permissions.AnyAsync(p => p.Name == permission.Name))
                    await context.Permissions.AddAsync(permission);
            }

            await context.SaveChangesAsync();

            // ==================== 6. أول مدير نظام ====================
            // لا كلمة مرور في الكود: يُنشأ فقط إن لم يوجد أي مستخدم بدور SuperAdmin، من الإعدادات Seed:AdminEmail / Seed:AdminPassword
            // (في الإنتاج متغيرا البيئة Seed__AdminEmail و Seed__AdminPassword لمرة واحدة، ثم يُحذفان — docs/DEPLOYMENT.md)
            var superAdminRole = await context.Roles.FirstAsync(r => r.Name == "SuperAdmin");
            if (!await context.Users.AnyAsync(u => u.RoleId == superAdminRole.Id))
            {
                var email = configuration["Seed:AdminEmail"]?.Trim();
                var password = configuration["Seed:AdminPassword"];
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                {
                    logger.LogWarning("لا يوجد مدير نظام. اضبط Seed:AdminEmail و Seed:AdminPassword (متغيرا البيئة Seed__AdminEmail و Seed__AdminPassword) ثم أعد التشغيل لإنشائه.");
                }
                else if (Application.Common.PasswordRules.Problem(password, email) is { } weak)
                {
                    logger.LogWarning("لم يُنشأ مدير النظام: كلمة المرور في Seed:AdminPassword ضعيفة — {Problem}.", weak);
                }
                else if (await context.Users.AnyAsync(u => u.Email == email))
                {
                    logger.LogWarning("لم يُنشأ مدير النظام: البريد {Email} مستخدم لحساب آخر.", email);
                }
                else
                {
                    await context.Users.AddAsync(new User
                    {
                        FullName = "Super Admin",
                        Email = email,
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                        RoleId = superAdminRole.Id,
                        // SuperAdmin لا يتبع لفرع أو قسم أو مكتب
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    });
                    await context.SaveChangesAsync();
                    logger.LogWarning("أُنشئ مدير النظام الأول ({Email}). احذف Seed:AdminPassword من الإعدادات وغيّر كلمة المرور بعد أول دخول.", email);
                }
            }

            // ==================== 7. ربط الصلاحيات بالأدوار ====================
            // السوبر ادمن يملك كل الصلاحيات دائماً (أي صلاحية جديدة في AppPermissions تصله تلقائياً)
            await EnsureRolePermissionsAsync(context, "SuperAdmin", AppPermissions.All.Select(p => p.Name));

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// مواقع قديمة بلا محافظة (كانت تتبع "منطقة" قبل حذفها): تُحسب محافظتها من إحداثياتها مرة واحدة.
        /// من لا إحداثيات لها أو تقع خارج المحافظات تبقى فارغة وتُصحَّح عند تعديل الموقع.
        /// </summary>
        public static async Task BackfillSiteGovernoratesAsync(DataContext context)
        {
            var sites = await context.Sites
                .Where(s => s.GovernorateCode == "" && s.Latitude != null && s.Longitude != null)
                .ToListAsync();
            if (sites.Count == 0) return;

            foreach (var site in sites)
                site.GovernorateCode = Governorates.Locate(site.Latitude!.Value, site.Longitude!.Value)?.Code ?? string.Empty;

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// تركيبات قبل الإصدار 1.1.0 بلا وحدة مالكة: تأخذ قسم وفرع من أضافها (من سجل تغييرات الأجهزة)، وإلا القسم في
        /// الإعداد القديم DeviceInventory:OwnerDepartmentId إن وُجد. ما بقي بلا وحدة (أضافه مدير بلا فرع) يراه من يملك
        /// نظرة المؤسسة ويحدد قسمه من نموذج التركيب. التشغيل المتكرر يتناول ما بقي بلا وحدة فقط.
        /// </summary>
        public static async Task BackfillInstallationUnitsAsync(DataContext context, IConfiguration configuration)
        {
            var orphans = await context.DeviceSites.Where(ds => ds.BranchId == null).ToListAsync();
            if (orphans.Count == 0) return;

            var ids = orphans.Select(o => o.Id).ToList();
            var creators = await context.DeviceInventoryLogs.AsNoTracking()
                .Where(l => l.EntityType == DeviceInventoryEntity.Installation && ids.Contains(l.EntityId)
                    && (l.Action == DeviceInventoryAction.Created || l.Action == DeviceInventoryAction.Imported)
                    && l.User.BranchId != null)
                .OrderBy(l => l.CreatedAt)
                .Select(l => new { l.EntityId, l.User.BranchId, l.User.DepartmentId })
                .ToListAsync();
            var byInstallation = creators.GroupBy(c => c.EntityId).ToDictionary(g => g.Key, g => g.First());

            var ownerDepartmentId = configuration.GetValue<int?>("DeviceInventory:OwnerDepartmentId");
            var fallback = ownerDepartmentId is int departmentId
                ? await context.Departments.AsNoTracking().Where(d => d.Id == departmentId).Select(d => new { d.Id, d.BranchId }).FirstOrDefaultAsync()
                : null;

            var changed = false;
            foreach (var installation in orphans)
            {
                if (byInstallation.TryGetValue(installation.Id, out var creator))
                {
                    installation.BranchId = creator.BranchId;
                    installation.DepartmentId = creator.DepartmentId;
                    changed = true;
                }
                else if (fallback != null)
                {
                    installation.BranchId = fallback.BranchId;
                    installation.DepartmentId = fallback.Id;
                    changed = true;
                }
            }
            if (changed) await context.SaveChangesAsync();
        }

        /// <summary>
        /// كلمات سر الأجهزة المحفوظة نصاً قبل التشفير (2026-10-05): تُشفَّر مرة واحدة عند التشغيل.
        /// المشفّرة (enc:v1:) تُتخطّى، فالتشغيل المتكرر لا يغيّر شيئاً.
        /// </summary>
        public static async Task EncryptDevicePasswordsAsync(DataContext context, Application.Interfaces.DeviceInventory.IDevicePasswordProtector protector)
        {
            var plain = await context.DeviceSites.Where(ds => ds.Pass != "" && !ds.Pass.StartsWith("enc:v1:")).ToListAsync();
            if (plain.Count == 0) return;

            foreach (var installation in plain)
                installation.Pass = protector.Protect(installation.Pass);

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// إجازات معتمدة قبل 2026-10-04 (قبل الأجزاء): يُنشأ لكل منها جزء لكل شهر بحالة دفعها القديمة
        /// وأيامها التقويمية كما حُسبت وقتها، كي يبقى الحد الشهري صحيحاً. مرة واحدة (من لا أجزاء له فقط).
        /// </summary>
        public static async Task BackfillVacationSegmentsAsync(DataContext context)
        {
            var legacy = await context.Vacation
                .Where(v => v.Status == VacationStatus.Approved && v.FinalApprovedAt == null && !v.Segments.Any())
                .ToListAsync();
            if (legacy.Count == 0) return;

            foreach (var v in legacy)
            {
                for (var from = v.StartVac.Date; from <= v.EndVac.Date;)
                {
                    var monthEnd = new DateTime(from.Year, from.Month, 1).AddMonths(1).AddDays(-1);
                    var to = monthEnd < v.EndVac.Date ? monthEnd : v.EndVac.Date;
                    v.Segments.Add(new VacationSegment
                    {
                        StartDate = from,
                        EndDate = to,
                        IsPaid = v.IsPaid,
                        Days = (to - from).Days + 1
                    });
                    from = to.AddDays(1);
                }

                var days = v.Segments.Sum(x => x.Days);
                v.PaidDays = v.IsPaid ? days : 0;
                v.UnpaidDays = v.IsPaid ? 0 : days;
            }

            await context.SaveChangesAsync();
        }

        private static async Task EnsureRolePermissionsAsync(
            DataContext context,
            string roleName,
            IEnumerable<string> permissionNames)
        {
            var role = await context.Roles.FirstAsync(r => r.Name == roleName);
            var permissions = await context.Permissions
                .Where(p => permissionNames.Contains(p.Name))
                .ToListAsync();

            foreach (var permission in permissions)
            {
                if (!await context.RolePermissions.AnyAsync(rp =>
                        rp.RoleId == role.Id && rp.PermissionId == permission.Id))
                {
                    await context.RolePermissions.AddAsync(new RolePermission
                    {
                        RoleId = role.Id,
                        PermissionId = permission.Id
                    });
                }
            }
        }

        /// <summary>
        /// محاضر جلسات الفض المؤرشفة قبل الترحيل Supervision_Contracting_Details: يُثبَّت جدول عروضها من حالها الآن (رتبها تُحسب في الكود، فلا
        /// تُملأ بالترحيل). فائز انسحب بعد ترسيته كان في الجلسة المالية ينافس.
        /// </summary>
        public static async Task BackfillTenderSessionResultsAsync(DataContext context)
        {
            var sessions = await context.SupervisionTenderSessions.Include(s => s.Document)
                .Where(s => s.Document.Status == SupervisionDocumentStatus.Archived && !s.Results.Any()).ToListAsync();
            var service = new SupervisionBidService(context);
            foreach (var session in sessions)
            {
                var tenderId = session.Document.TenderId!.Value;
                var tender = await context.SupervisionTenders.AsNoTracking().Include(t => t.Criteria).FirstAsync(t => t.Id == tenderId);
                var awarded = await context.SupervisionTenderAwards.Where(a => a.Document.TenderId == tenderId && a.Document.Status == SupervisionDocumentStatus.Archived)
                    .Select(a => a.BidId).ToListAsync();
                var bids = await service.GetForTenderAsync(tenderId);
                foreach (var bid in bids.Where(b => awarded.Contains(b.Id))) (bid.Status, bid.ExclusionReason) = ((int)SupervisionTenderRules.Finalist(tender.Path), null);
                session.Results.AddRange(SupervisionTenderSessionResults.Of(tender, session.Phase, bids));
            }
            if (sessions.Count > 0) await context.SaveChangesAsync();
        }

        /// <summary>
        /// مرفقات الدراسات المنقولة بالترحيل Study_Diwan_Transactions (كتب الرد المركزي) حُفظت بحجم 0 لأن الجدول القديم لم يحفظه:
        /// يُقرأ الحجم من الملف في مجلد المرفقات عند كل إقلاع للسطور التي ما زالت 0 فقط. الملف الغائب يُترك ويُسجَّل تحذيراً.
        /// </summary>
        public static async Task BackfillStudyAttachmentSizesAsync(DataContext context, Application.Interfaces.Common.IFileStore files, ILogger logger)
        {
            var rows = await context.StudyAttachments.Where(a => a.Size == 0).ToListAsync();
            if (rows.Count == 0) return;
            foreach (var row in rows)
            {
                try
                {
                    await using var stream = files.OpenRead(row.StorageKey);
                    row.Size = stream.Length;
                }
                catch (Exception ex) when (ex is KeyNotFoundException or IOException or UnauthorizedAccessException or ArgumentException)
                {
                    logger.LogWarning("تعذّر قراءة حجم مرفق الدراسات {Id} ({Key}): {Message}", row.Id, row.StorageKey, ex.Message);
                }
            }
            await context.SaveChangesAsync();
        }
    }
}
