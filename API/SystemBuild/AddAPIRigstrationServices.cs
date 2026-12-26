using API.Authorization;
using API.Hubs;
using API.Middlewares;
using Application;
using Application.Common;
using Application.Interfaces.Common;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace API.SystemBuild
{
    public static class AddAPIRigstrationServices
    {
        public static IServiceCollection AddAPIServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // أخطاء ربط الطلب (JSON خاطئ النوع، حقل ناقص…) تعود بالشكل الموحّد نفسه وبعربية دائماً بدل نص إطار العمل بالإنجليزية
            services.AddControllers(options => options.Filters.Add<API.Filters.MinimumDateFilter>()).ConfigureApiBehaviorOptions(options =>
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState
                        .Where(entry => entry.Value?.Errors.Count > 0)
                        .SelectMany(entry => entry.Value!.Errors.Select(error => new
                        {
                            property = entry.Key,
                            message = ApiErrorText.Translate(entry.Key, string.IsNullOrEmpty(error.ErrorMessage) ? error.Exception?.Message ?? string.Empty : error.ErrorMessage)
                        }))
                        .GroupBy(error => error.message).Select(group => group.First()).ToList();
                    // «البيانات المرسلة ناقصة» نتيجة جانبية لخطأ حقل آخر فلا تُعرض معه
                    if (errors.Count > 1) errors.RemoveAll(error => error.message == "البيانات المرسلة ناقصة");
                    return new BadRequestObjectResult(new { statusCode = 400, message = "خطأ في البيانات المدخلة", errors });
                });

            // الإشعارات اللحظية (SignalR)
            services.AddSignalR();
            services.AddSingleton<LiveSessions>();
            services.AddSingleton<ILiveSessions>(sp => sp.GetRequiredService<LiveSessions>());

            // حد المحاولات لكل جهاز على الدخول وتغيير كلمة المرور (LoginRules) — 429 برسالة عربية
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, token) => new ValueTask(
                    context.HttpContext.Response.WriteAsJsonAsync(new { message = LoginRules.TooManyFromDevice }, token));
                options.AddPolicy(LoginRules.RateLimitPolicy, http => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                    {
                        PermitLimit = LoginRules.AttemptsPerDevicePerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
            });
            services.AddScoped<INotificationPusher, SignalRNotificationPusher>();
            // «تغيّرت البيانات» بعد كل طلب حفظ (DataChangeCollector في Infrastructure يجمع والبث هنا)
            services.AddSingleton<IDataChangePublisher, SignalRDataChangePublisher>();
            services.AddEndpointsApiExplorer();

            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "EWMS",
                    Version = "v1",
                    Description = "featured API",
                    Contact = new OpenApiContact
                    {
                        Name = "Khaled Alhossien",
                        Email = "hossink131@gmail.com"
                    }
                });

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "Enter: {your token} without {Bearer}",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT"
                });

                c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
            });

            services.AddApplicationServices();
            services.AddInfrastructureServices(configuration);
            services.AddHttpContextAccessor();
            services.AddHostedService<API.Background.TaskReminderWorker>();   // تذكيرات مواعيد المهام

            // روابط التنزيل قصيرة العمر (?token=): مخطط مصادقة إضافي لا يُستعمل إلا حيث تطلبه نقطة النهاية صراحةً
            services.AddAuthentication().AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, API.Downloads.DownloadTokenAuthentication>(
                API.Downloads.DownloadTokenAuthentication.SchemeName, null);

            services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
            services.AddAuthorization(options =>
            {
                // سياسة بنفس الاسم لكل صلاحية في AppPermissions (المصدر الوحيد للصلاحيات)
                foreach (var permission in AppPermissions.All.Select(p => p.Name))
                    options.AddPolicy(permission, policy =>
                        policy.Requirements.Add(new PermissionRequirement(permission)));

                // سياسات "أيّ من" (AppPermissions.AnyOf) — منها AnyDeviceView لقراءة توثيق الأجهزة
                foreach (var (name, permissions) in AppPermissions.AnyOf)
                    options.AddPolicy(name, policy => policy.Requirements.Add(new PermissionRequirement(permissions)));
            });

            return services;
        }
    }
}
