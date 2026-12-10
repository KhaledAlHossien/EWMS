using Application.Interfaces;
using Application.Common;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace Infrastructure
{
    public static class AddInfrastructureRigstrationServices
    {
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // ==================== DbContext ====================
            services.AddDbContext<DataContext>(opt =>
                opt.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));
            // يجمع مجالات ما حُفظ في الطلب ويبثّها لحظياً عند نهايته (IDataChangePublisher)
            services.AddScoped<DataChangeCollector>();

            // ==================== Services / Repositories ====================
            services.AddScoped<IBranchService, BranchService>();
            services.AddScoped<IDepartmentService, DepartmentService>();
            services.AddScoped<IOfficeService, OfficeService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IUserPermissionService, UserPermissionService>();
            services.AddScoped<IUserSignatureService, UserSignatureService>();
            services.AddScoped<IAssignedTaskService, AssignedTaskService>();
            services.AddScoped<IAssignedTaskPlanningService, AssignedTaskPlanningService>();
            services.AddSingleton<IAssignedTaskSpreadsheet, Infrastructure.Files.AssignedTaskSpreadsheet>();
            services.AddScoped<IMapService, MapService>();
            services.AddScoped<IMapLayerService, MapLayerService>();
            services.AddScoped<IMapEntryService, MapEntryService>();
            services.AddScoped<IMapEntryFileService, MapEntryFileService>();
            // مزوّدات طبقات الخرائط من بيانات النظام — ميزة جديدة سجلاتها على المواقع = مزوّد جديد هنا
            services.AddScoped<IMapLayerProvider, DevicesMapLayerProvider>();
            services.AddScoped<IMapLayerProvider, StudiesMapLayerProvider>();
            services.AddSingleton<IMapLayerSettings>(new MapLayerSettings(configuration));
            // محتوى المرفقات: القاعدة (الافتراضي) أو مجلد/مشاركة SMB (FileStorage:Mode=FileSystem)
            services.AddSingleton(new Infrastructure.Files.FileStorageSettings(configuration));
            services.AddSingleton<IFileStore, Infrastructure.Files.FileStore>();
            services.AddScoped<IFileStoreSweeper, Infrastructure.Files.FileStoreSweeper>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IPermissionService, PermissionService>();
            services.AddScoped<IRolePermissionService, RolePermissionService>();
            services.AddScoped<IVacationService, VacationService>();
            services.AddScoped<IVacationTypeService, VacationTypeService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<ISiteService, SiteService>();
            services.AddScoped<IDeviceService, DeviceService>();
            services.AddScoped<IDeviceSiteService, DeviceSiteService>();
            services.AddScoped<IDeviceInventoryLogService, DeviceInventoryLogService>();
            services.AddSingleton<IDevicePasswordProtector, Infrastructure.Security.DevicePasswordProtector>();
            services.AddSingleton<IDownloadTokenService, Infrastructure.Security.DownloadTokenService>();   // روابط تنزيل قصيرة العمر (ZIP المخططات)
            services.AddSingleton<IDeviceSpreadsheet, Infrastructure.Files.DeviceSpreadsheet>();

            // مركز التقارير: تقرير جديد = صنف واحد هنا (الترتيب = ترتيب العرض) + صلاحية سحب في AppPermissions
            services.AddSingleton<IReportSpreadsheet, Infrastructure.Files.ReportSpreadsheet>();
            services.AddScoped<IReportLogService, ReportLogService>();
            services.AddScoped<IReport, Infrastructure.Reports.VacationsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.VacationUsageReport>();
            services.AddScoped<IReport, Infrastructure.Reports.UsersReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StructureReport>();
            services.AddScoped<IReport, Infrastructure.Reports.MaintenanceRequestsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.TechniciansReport>();
            services.AddScoped<IReport, Infrastructure.Reports.SparePartMovementsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.SparePartStockReport>();
            services.AddScoped<IReport, Infrastructure.Reports.InstallationsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.SitesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.MapEntriesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyRequestsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StalledStudiesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyAssignmentDeadlinesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyDiwanReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudySignaturesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyCostsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyBuildingsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyResourcesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyRecommendationsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyProjectsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyLateStagesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyTaskLoadReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyQualityReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyDrawingsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.StudyDeliveredProjectsReport>();

            // الصيانة
            services.AddScoped<IDeviceTypeService, DeviceTypeService>();
            services.AddScoped<IDeviceCompanyService, DeviceCompanyService>();
            services.AddScoped<IDamageTypeService, DamageTypeService>();
            services.AddScoped<IPublicHolidayService, PublicHolidayService>();
            services.AddScoped<IWelcomeMessageService, WelcomeMessageService>();
            services.AddScoped<IWorkdaySettingsService, WorkdaySettingsService>();
            services.AddScoped<IWorkdayService, WorkdayService>();
            services.AddScoped<IMaintenanceRequestStatusService, MaintenanceRequestStatusService>();
            services.AddScoped<IDeviceMaintenanceService, DeviceMaintenanceService>();
            services.AddScoped<IMaintenanceRequestService, MaintenanceRequestService>();
            services.AddScoped<IMaintenanceTaskService, MaintenanceTaskService>();
            services.AddScoped<IToDoListService, ToDoListService>();
            services.AddScoped<ISparePartService, SparePartService>();

            // فرع الدراسات المركزية
            services.AddScoped<IStudyLookupService, StudyLookupService>();
            services.AddScoped<IStudyNumberService, StudyNumberService>();
            services.AddScoped<IStudyRequestService, StudyRequestService>();
            services.AddScoped<IStudyAssignmentService, StudyAssignmentService>();
            services.AddScoped<IStudyResponseService, StudyResponseService>();
            services.AddScoped<IStudyStartOrderService, StudyStartOrderService>();
            services.AddScoped<IStudyDiwanTransactionService, StudyDiwanTransactionService>();
            services.AddScoped<IStudyProjectService, StudyProjectService>();
            services.AddScoped<IStudyStageService, StudyStageService>();
            services.AddScoped<IStudyDrawingService, StudyDrawingService>();
            services.AddScoped<IStudyApprovalService, StudyApprovalService>();
            services.AddScoped<IStudyAttachmentService, StudyAttachmentService>();
            services.AddScoped<IStudyActivityLogService, StudyActivityLogService>();
            services.AddScoped<IStudyReferenceService, StudyReferenceService>();

            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<IPasswordHasher, PasswordHasher>();

            // ==================== JWT Services ====================
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<IAuthService, AuthService>();

            // ==================== JWT Authentication ====================
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidIssuer = configuration["JwtSettings:Issuer"],
                    ValidAudience = configuration["JwtSettings:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(configuration["JwtSettings:Key"]!))
                };

                options.Events = new JwtBearerEvents
                {
                    // WebSocket (SignalR) لا يستطيع إرسال هيدر Authorization — التوكن يأتي في الـ query
                    // نقبله فقط لمسار الـ hubs، ثم يمر بنفس فحص الإبطال في OnTokenValidated
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(accessToken)
                            && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                        {
                            context.Token = accessToken;
                        }
                        return Task.CompletedTask;
                    },

                    // ✅ التحقق من أن التوكن موجود في قاعدة البيانات ولم يُبطَل
                    OnTokenValidated = async context =>
                    {
                        try
                        {
                            var db = context.HttpContext.RequestServices.GetRequiredService<DataContext>();

                            // يُفحص الرمز الذي تحقّق منه المعالج نفسه (منه أُخذت الهوية)، لا ما في الترويسة أو الـ query:
                            // قراءته من مكان آخر تسمح بهوية من رمز مُبطَل وفحص إبطال على رمز سليم.
                            if (context.SecurityToken is not JsonWebToken jwt)
                            {
                                context.Fail("Unsupported token");
                                return;
                            }

                            var hash = TokenHash.Of(jwt.EncodedToken);
                            var userToken = await db.UserTokens
                                .FirstOrDefaultAsync(t => t.TokenHash == hash);

                            if (userToken == null || userToken.IsRevoked || userToken.ExpiresAt < DateTime.UtcNow)
                            {
                                context.Fail("Token revoked or expired");
                                return;
                            }

                            // يحمله اتصال SignalR كي يُقطع عند إبطال هذه الجلسة (ILiveSessions)
                            ((ClaimsIdentity)context.Principal!.Identity!)
                                .AddClaim(new Claim(TokenHash.ClaimType, hash));
                        }
                        catch (Exception ex)
                        {
                            context.Fail($"Token validation error: {ex.Message}");
                        }
                    },

                    // ⚠️ لا نكتب أي شيء هنا — نترك OnChallenge يتولى الرد
                    OnAuthenticationFailed = context =>
                    {
                        // فقط نسجّل الحدث
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("JwtBearer");
                        logger.LogWarning("Authentication failed: {Message}", context.Exception?.Message);
                        return Task.CompletedTask;
                    },

                    // ✅ هنا نكتب الرد الوحيد
                    OnChallenge = context =>
                    {
                        context.HandleResponse(); // يمنع ASP.NET من الكتابة الافتراضية

                        if (context.Response.HasStarted)
                            return Task.CompletedTask;

                        context.Response.StatusCode = 401;
                        context.Response.ContentType = "application/json";

                        return context.Response.WriteAsync(
                            System.Text.Json.JsonSerializer.Serialize(new
                            {
                                statusCode = 401,
                                message = "Authorization required - please login"
                            }));
                    },

                    // ✅ 403
                    OnForbidden = context =>
                    {
                        if (context.Response.HasStarted)
                            return Task.CompletedTask;

                        context.Response.StatusCode = 403;
                        context.Response.ContentType = "application/json";

                        return context.Response.WriteAsync(
                            System.Text.Json.JsonSerializer.Serialize(new
                            {
                                statusCode = 403,
                                message = "ليس لديك صلاحية لهذا الإجراء"
                            }));
                    }
                };
            });

            return services;
        }
    }
}
