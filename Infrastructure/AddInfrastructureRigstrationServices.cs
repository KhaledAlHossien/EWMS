using System.Security.Claims;
using System.Text;
using Application.Common;
using Application.Interfaces.AssignedTasks;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Common;
using Application.Interfaces.Dashboard;
using Application.Interfaces.DeviceInventory;
using Application.Interfaces.Identity;
using Application.Interfaces.Maintenance;
using Application.Interfaces.MapLayers;
using Application.Interfaces.Notifications;
using Application.Interfaces.Organization;
using Application.Interfaces.Reports;
using Application.Interfaces.SystemSettings;
using Application.Interfaces.ToDoLists;
using Application.Interfaces.Vacations;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Repositories.AssignedTasks;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Infrastructure.Persistence.Repositories.EngineeringSupervision;
using Infrastructure.Persistence.Repositories.Dashboard;
using Infrastructure.Persistence.Repositories.DeviceInventory;
using Infrastructure.Persistence.Repositories.Identity;
using Infrastructure.Persistence.Repositories.Maintenance;
using Infrastructure.Persistence.Repositories.MapLayers;
using Infrastructure.Persistence.Repositories.Notifications;
using Infrastructure.Persistence.Repositories.Organization;
using Infrastructure.Persistence.Repositories.Reports;
using Infrastructure.Persistence.Repositories.SystemSettings;
using Infrastructure.Persistence.Repositories.ToDoLists;
using Infrastructure.Persistence.Repositories.Vacations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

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
            services.AddScoped<IMapLayerProvider, SupervisionMapLayerProvider>();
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
            services.AddSingleton<ISupervisionItemsSpreadsheet, Infrastructure.Files.SupervisionItemsSpreadsheet>();
            services.AddSingleton<ISupervisionQuantitiesSpreadsheet, Infrastructure.Files.SupervisionQuantitiesSpreadsheet>();
            services.AddSingleton<ISupervisionMaterialsSpreadsheet, Infrastructure.Files.SupervisionMaterialsSpreadsheet>();
            services.AddSingleton<ISupervisionPricesSpreadsheet, Infrastructure.Files.SupervisionPricesSpreadsheet>();
            services.AddScoped<IReportLogService, ReportLogService>();
            services.AddScoped<IReport, Infrastructure.Reports.Vacations.VacationsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.Vacations.VacationUsageReport>();
            services.AddScoped<IReport, Infrastructure.Reports.Organization.UsersReport>();
            services.AddScoped<IReport, Infrastructure.Reports.Organization.StructureReport>();
            services.AddScoped<IReport, Infrastructure.Reports.Maintenance.MaintenanceRequestsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.Maintenance.TechniciansReport>();
            services.AddScoped<IReport, Infrastructure.Reports.Maintenance.SparePartMovementsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.Maintenance.SparePartStockReport>();
            services.AddScoped<IReport, Infrastructure.Reports.DeviceInventory.InstallationsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.DeviceInventory.SitesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.DeviceInventory.MapEntriesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyRequestsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StalledStudiesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyAssignmentDeadlinesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyDiwanReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudySignaturesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyCostsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyBuildingsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyResourcesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyRecommendationsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyProjectsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyLateStagesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyTaskLoadReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyQualityReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyDrawingsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.CentralStudies.StudyDeliveredProjectsReport>();
            // الإشراف الهندسي: التعاقد، ثم التنفيذ
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionIndicatorsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionStalledReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionTendersReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionBidsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionContractorsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionGuaranteesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionProjectsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionContractsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionChangesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionPenaltiesReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionWarningsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionVisitsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionFindingsReport>();
            services.AddScoped<IReport, Infrastructure.Reports.EngineeringSupervision.SupervisionDocumentsReport>();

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

            // فرع الإشراف الهندسي
            services.AddScoped<ISupervisionSettingsService, SupervisionSettingsService>();
            services.AddScoped<ISupervisionExecutingBranchService, SupervisionExecutingBranchService>();
            services.AddScoped<ISupervisionContractorService, SupervisionContractorService>();
            services.AddScoped<ISupervisionStudyService, SupervisionStudyService>();
            services.AddScoped<ISupervisionProjectService, SupervisionProjectService>();
            services.AddScoped<ISupervisionBoqService, SupervisionBoqService>();
            services.AddScoped<ISupervisionContractService, SupervisionContractService>();
            services.AddScoped<ISupervisionGuaranteeService, SupervisionGuaranteeService>();
            services.AddScoped<ISupervisionNumberService, SupervisionNumberService>();
            services.AddScoped<ISupervisionDocumentService, SupervisionDocumentService>();
            services.AddScoped<ISupervisionVisitService, SupervisionVisitService>();
            services.AddScoped<ISupervisionFindingService, SupervisionFindingService>();
            services.AddScoped<ISupervisionQuantityService, SupervisionQuantityService>();
            services.AddScoped<ISupervisionMaterialService, SupervisionMaterialService>();
            services.AddScoped<ISupervisionApprovalService, SupervisionApprovalService>();
            services.AddScoped<ISupervisionPriceMatchService, SupervisionPriceMatchService>();
            services.AddScoped<ISupervisionPenaltyService, SupervisionPenaltyService>();
            services.AddScoped<ISupervisionChangeService, SupervisionChangeService>();
            services.AddScoped<ISupervisionWarningService, SupervisionWarningService>();
            services.AddScoped<ISupervisionAcceptanceService, SupervisionAcceptanceService>();
            services.AddScoped<ISupervisionInvestmentHandoverService, SupervisionInvestmentHandoverService>();
            services.AddScoped<ISupervisionEvaluationService, SupervisionEvaluationService>();
            services.AddScoped<ISupervisionFollowUpService, SupervisionFollowUpService>();
            services.AddScoped<ISupervisionRetry, SupervisionRetry>();
            services.AddScoped<ISupervisionTenderService, SupervisionTenderService>();
            services.AddScoped<ISupervisionBidService, SupervisionBidService>();
            services.AddScoped<ISupervisionChecklistService, SupervisionChecklistService>();
            services.AddScoped<ISupervisionTenderSessionService, SupervisionTenderSessionService>();
            services.AddScoped<ISupervisionTenderAwardService, SupervisionTenderAwardService>();
            services.AddScoped<ISupervisionDashboardService, SupervisionDashboardService>();
            services.AddScoped<ISupervisionIndicatorService, SupervisionIndicatorService>();
            services.AddScoped<ISupervisionComplaintService, SupervisionComplaintService>();
            services.AddScoped<ISupervisionAttachmentService, SupervisionAttachmentService>();
            services.AddScoped<ISupervisionActivityLogService, SupervisionActivityLogService>();
            services.AddScoped<ISupervisionLookupService, SupervisionLookupService>();
            services.AddScoped<ISupervisionReferenceService, SupervisionReferenceService>();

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
