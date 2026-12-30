using System.Security.Claims;
using API.SystemBuild;
using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Attachments.Commands.Upload;
using Application.Features.EngineeringSupervision.Boqs.Commands.Create;
using Application.Features.EngineeringSupervision.Contractors.Commands.Create;
using Application.Features.EngineeringSupervision.Contracts.Commands.Certify;
using Application.Features.EngineeringSupervision.Contracts.Commands.Create;
using Application.Features.EngineeringSupervision.Contracts.Commands.Sign;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Create;
using Application.Features.EngineeringSupervision.Projects.Commands.Create;
using Application.Interfaces.Common;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.DeviceInventory;
using Domain.Entities.EngineeringSupervision;
using Domain.Entities.Identity;
using Domain.Entities.Notifications;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Files;
using Infrastructure.Persistence.Data;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>
/// منصة اختبارات الإشراف: حاوية خدمات الـ API الحقيقية فوق قاعدة في الذاكرة ومجلد مرفقات مؤقت. كل أمر يمر بمسار الطلب نفسه
/// (التحقق ثم المعالج ثم المستودع) باسم مستخدم له دور وصلاحيات، ونسخة السجل (RowVersion) تتغيّر مع كل حفظ كما في SQL Server.
/// </summary>
internal sealed partial class SupervisionWorld : IDisposable
{
    public const int Branch = 1, OtherBranch = 2, StudiesBranch = 3;
    /// <summary>رئيس فرع الإشراف: كل صلاحيات الإشراف في فرعه</summary>
    public const int Head = 10;
    /// <summary>موظف في فرع الإشراف بصلاحيات العرض فقط (ومتابع المشاريع)</summary>
    public const int Follower = 11;
    /// <summary>كل صلاحيات الإشراف لكن في فرع آخر</summary>
    public const int Stranger = 12;
    /// <summary>كل صلاحيات الإشراف مع نظرة المؤسسة، وبلا فرع</summary>
    public const int Organization = 13;
    /// <summary>موظف في فرع الدراسات</summary>
    public const int StudyEngineer = 14;
    public const int Executing = 1, OtherExecuting = 2, Site = 1, Owner = 1, SubOwner = 1, Study = 100;

    public static readonly string[] AllSupervision = AppPermissions.All.Select(p => p.Name).Where(n => n.Contains("Supervision")).Distinct().ToArray();
    /// <summary>أصغر PDF يقبله فحص المحتوى</summary>
    public static readonly byte[] Pdf = "%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF\n"u8.ToArray();

    private readonly string _root = Path.Combine(Path.GetTempPath(), "ewms-supervision-tests", Guid.NewGuid().ToString("N"));
    private readonly CurrentHttp _http = new();
    private readonly ServiceProvider _provider;

    /// <summary>تسجيل خدمات الـ API مرة واحدة لكل التشغيل (فحص التجميعات أبطأ ما في البناء)، ولكل اختبار نسخته منه</summary>
    private static readonly Lazy<ServiceCollection> Api = new(() =>
    {
        var config = Config([]);
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddLogging();
        services.AddAPIServices(config);
        services.RemoveAll<DbContextOptions<DataContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<DataContext>>();
        services.Replace(ServiceDescriptor.Scoped<INotificationPusher, SilentPusher>());
        services.Replace(ServiceDescriptor.Singleton<IDataChangePublisher, SilentPublisher>());
        return services;
    });

    private static IConfiguration Config(Dictionary<string, string?> more) => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>(more)
    {
        ["ConnectionStrings:DefaultConnection"] = "Server=(localdb)\\none;Database=none",
        ["JwtSettings:Key"] = new string('k', 64),
        ["JwtSettings:Issuer"] = "test",
        ["JwtSettings:Audience"] = "test"
    }).Build();

    public SupervisionWorld()
    {
        Directory.CreateDirectory(_root);
        var services = new ServiceCollection();
        foreach (var service in Api.Value) ((ICollection<ServiceDescriptor>)services).Add(service);
        var (name, stamp) = (Guid.NewGuid().ToString(), new RowVersionStamp());
        services.AddDbContext<DataContext>(o => o.UseInMemoryDatabase(name)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .ReplaceService<IModelCustomizer, RowVersionModel>()
            .AddInterceptors(stamp));
        services.Replace(ServiceDescriptor.Singleton(new FileStorageSettings(Config(new() { ["FileStorage:Root"] = _root }))));
        services.Replace(ServiceDescriptor.Singleton<IHttpContextAccessor>(_http));
        services.Replace(ServiceDescriptor.Singleton<ISupervisionNumberService, MemoryNumbers>());
        _provider = services.BuildServiceProvider();
        Seed();
    }

    // ════════════════════ التشغيل ════════════════════

    /// <summary>طلب باسم المستخدم، في نطاق خدمات جديد كطلب HTTP مستقل</summary>
    public async Task<T> As<T>(int userId, IRequest<T> request)
    {
        _http.HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, userId.ToString())])) };
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
    }

    /// <summary>خدمة بلا مستخدم حالي، كما في العامل الخلفي</summary>
    public async Task<T> Background<TService, T>(Func<TService, Task<T>> run) where TService : notnull
    {
        _http.HttpContext = null;
        await using var scope = _provider.CreateAsyncScope();
        return await run(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public T Read<T>(Func<DataContext, T> read)
    {
        using var scope = _provider.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<DataContext>());
    }

    public void Change(Action<DataContext> change)
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();
        change(db);
        db.SaveChanges();
    }

    public List<Notification> NotesOf(int userId) => Read(db => db.Notifications.AsNoTracking().Where(n => n.UserId == userId).OrderBy(n => n.Id).ToList());

    public List<SupervisionActivityLog> LogOf(SupervisionEntityType type, int id) =>
        Read(db => db.SupervisionActivityLogs.AsNoTracking().Where(l => l.EntityType == type && l.EntityId == id).OrderBy(l => l.Id).ToList());

    // ════════════════════ الأشخاص ════════════════════

    public void AddUser(int id, int? branchId, string name, params string[] permissions) => Change(db => AddUser(db, id, branchId, name, permissions));

    private static void AddUser(DataContext db, int id, int? branchId, string name, IEnumerable<string> permissions)
    {
        db.Roles.Add(new Role { Id = id, Name = $"Role-{id}" });
        db.Users.Add(new User { Id = id, RoleId = id, BranchId = branchId, FullName = name, Email = $"user{id}@test.invalid", PasswordHash = "x", IsActive = true });
        var ids = db.Permissions.ToList().Concat(db.Permissions.Local).DistinctBy(p => p.Id).ToDictionary(p => p.Name, p => p.Id);
        db.RolePermissions.AddRange(permissions.Select(p => new RolePermission { RoleId = id, PermissionId = ids[p] }));
    }

    private void Seed() => Change(db =>
    {
        db.Database.EnsureCreated();   // بنود بطاقة التقييم (HasData)
        db.Branches.AddRange(new Branch { Id = Branch, Name = "الإشراف الهندسي" }, new Branch { Id = OtherBranch, Name = "فرع آخر" },
            new Branch { Id = StudiesBranch, Name = "الدراسات" });
        var names = AppPermissions.All.Select(p => p.Name).Distinct().ToArray();
        for (var i = 0; i < names.Length; i++) db.Permissions.Add(new Permission { Id = i + 1, Name = names[i] });
        AddUser(db, Head, Branch, "رئيس الإشراف", AllSupervision);
        AddUser(db, Follower, Branch, "المتابع", AllSupervision.Where(p => p.StartsWith("View")));
        AddUser(db, Stranger, OtherBranch, "رئيس فرع آخر", AllSupervision);
        AddUser(db, Organization, null, "الإدارة", AllSupervision.Append(AppPermissions.ViewOrganizationDashboard));
        AddUser(db, StudyEngineer, StudiesBranch, "مهندس الدراسات", []);

        db.SupervisionExecutingBranches.AddRange(
            new SupervisionExecutingBranch { Id = Executing, BranchId = Branch, Name = "تنفيذ دمشق", IsActive = true },
            new SupervisionExecutingBranch { Id = OtherExecuting, BranchId = OtherBranch, Name = "تنفيذ حلب", IsActive = true });
        db.Sites.Add(new Site { Id = Site, Name = "مدرسة الميدان", GovernorateCode = "SY01", Latitude = 33.49, Longitude = 36.3 });
        db.StudyBeneficiaries.Add(new StudyBeneficiary { Id = Owner, Name = "وزارة التربية", IsActive = true });
        db.StudySubBeneficiaries.Add(new StudySubBeneficiary { Id = SubOwner, MainBeneficiaryId = Owner, Name = "مديرية التربية", IsActive = true });
        db.StudyBranches.Add(new StudyBranch { Id = 1, BranchId = StudiesBranch, Code = 0, Name = "المركزية", Track = StudyTrack.Full, IsActive = true });
        AddStudy(db, Study, "0-26-1/R", "تأهيل مدرسة الميدان", StudyProjectStatus.Completed, deliveredAt: DateTime.Now.AddDays(-1));
    });

    // ════════════════════ دراسات ════════════════════

    public void AddStudy(int id, string code, string name, StudyProjectStatus status, DateTime? deliveredAt = null, int? siteId = null) =>
        Change(db => AddStudy(db, id, code, name, status, deliveredAt, siteId));

    private static void AddStudy(DataContext db, int id, string code, string name, StudyProjectStatus status, DateTime? deliveredAt, int? siteId = Site)
    {
        db.StudyRequests.Add(new StudyRequest
        {
            Id = id,
            BranchId = StudiesBranch,
            StudyBranchId = 1,
            CreatedByUserId = StudyEngineer,
            RequestNumber = $"R{id}",
            RequestDate = DateTime.Today,
            MainBeneficiaryId = Owner,
            MainBeneficiary = "وزارة التربية",
            SubBeneficiaryId = SubOwner,
            SubBeneficiary = "مديرية التربية",
            GovernorateCode = "SY01",
            Area = "الميدان",
            WorkType = StudyWorkType.MaintenanceAndRestoration,
            Status = StudyDocumentStatus.Approved,
            CreatedAt = DateTime.Now
        });
        db.StudyProjects.Add(new StudyProject
        {
            Id = id,
            RequestId = id,
            BranchId = StudiesBranch,
            SiteId = siteId,
            ManagerUserId = StudyEngineer,
            CreatedByUserId = StudyEngineer,
            Code = code,
            Name = name,
            PlannedStartDate = DateTime.Today.AddMonths(-3),
            PlannedEndDate = DateTime.Today,
            ActualEndDate = status == StudyProjectStatus.Completed ? deliveredAt : null,
            HandedOverAt = status == StudyProjectStatus.Completed ? deliveredAt : null,
            HandedOverByUserId = status == StudyProjectStatus.Completed && deliveredAt != null ? StudyEngineer : null,
            Status = status,
            QualityPhase = StudyQualityPhase.Archived,
            CreatedAt = DateTime.Now.AddMonths(-3)
        });
    }

    // ════════════════════ نماذج جاهزة ════════════════════

    /// <summary>مشروع قائم بلا دراسة</summary>
    public static SupervisionProjectFormDto ProjectForm(string code = "E-1") => new()
    {
        ExecutingBranchId = Executing,
        SiteId = Site,
        FollowerUserId = Follower,
        Code = code,
        Name = "تأهيل طريق",
        OwnerName = "البلدية",
        GovernorateCode = "SY01",
        WorkType = (int)StudyWorkType.Construction,
        ExecutionOrderNumber = "أمر-15",
        ExecutionOrderDate = DateTime.Today.AddDays(-2)
    };

    /// <summary>مشروع من دراسة: الهوية من الدراسة لا من النموذج</summary>
    public static SupervisionProjectFormDto StudyForm(int studyId = Study) => new()
    {
        StudyProjectId = studyId,
        ExecutingBranchId = Executing,
        FollowerUserId = Follower,
        ExecutionOrderNumber = "أمر-20",
        ExecutionOrderDate = DateTime.Today.AddDays(-1)
    };

    public Task<SupervisionProjectDto> Open(SupervisionProjectFormDto? form = null, int user = Head) =>
        As(user, new CreateSupervisionProjectCommand(form ?? ProjectForm()));

    public Task<SupervisionBoqDto> AddBoq(int projectId, params (string Code, decimal Quantity, decimal? Price)[] items) =>
        As(Head, new CreateSupervisionBoqCommand(projectId, new SupervisionBoqFormDto
        {
            Currency = (int)SupervisionCurrency.Usd,
            Items = items.Select(i => new SupervisionBoqItemFormDto
            {
                Code = i.Code,
                Section = "مدني",
                Description = $"وصف {i.Code}",
                Unit = "م3",
                Quantity = i.Quantity,
                EstimatedUnitPrice = i.Price
            }).ToList()
        }));

    public Task<SupervisionContractorDto> AddContractor(string name = "شركة البناء") =>
        As(Head, new CreateSupervisionContractorCommand(new SupervisionContractorFormDto { Kind = (int)SupervisionContractorKind.Contractor, Name = name }));

    public static SupervisionContractFormDto ContractForm(int projectId, int contractorId, decimal? value = 10_000m, params SupervisionContractItemFormDto[] items) => new()
    {
        ProjectId = projectId,
        ContractorId = contractorId,
        Title = "أعمال مدنية",
        Currency = (int)SupervisionCurrency.Usd,
        Value = value,
        DurationDays = 90,
        Items = [.. items]
    };

    public async Task<SupervisionContractDto> AddContract(int projectId, decimal? value = 10_000m, params SupervisionContractItemFormDto[] items) =>
        await As(Head, new CreateSupervisionContractCommand(ContractForm(projectId, (await AddContractor($"مقاول {Guid.NewGuid():N}")).Id, value, items)));

    /// <summary>عقد مستلم نهائياً: بلا واحد منه لا يُكمَل المشروع</summary>
    public async Task<SupervisionContractDto> AddFinished(int projectId)
    {
        var contract = await AddContract(projectId);
        Change(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).Status = SupervisionContractStatus.FinallyAccepted);
        return await Contract(contract.Id);
    }

    public Task<SupervisionContractDto> Sign(int contractId, string? number = null) =>
        As(Head, new SignSupervisionContractCommand(contractId, new SupervisionContractSignFormDto { Number = number ?? $"ع-{contractId}", ContractDate = DateTime.Today.AddDays(-1) }));

    public Task<SupervisionContractDto> Certify(int contractId) =>
        As(Head, new CertifySupervisionContractCommand(contractId, new SupervisionContractCertifyFormDto { CertifiedDate = DateTime.Today }));

    public static SupervisionGuaranteeFormDto GuaranteeForm(int contractId, decimal amount = 1_000m, DateTime? expiry = null) => new()
    {
        ContractId = contractId,
        Kind = (int)SupervisionGuaranteeKind.Final,
        Form = (int)SupervisionGuaranteeForm.BankGuarantee,
        Number = "ك-7",
        BankName = "المصرف التجاري",
        Amount = amount,
        Currency = (int)SupervisionCurrency.Usd,
        IssueDate = DateTime.Today.AddDays(-5),
        ExpiryDate = expiry
    };

    public Task<SupervisionGuaranteeDto> AddGuarantee(int contractId, decimal amount = 1_000m, DateTime? expiry = null) =>
        As(Head, new CreateSupervisionGuaranteeCommand(GuaranteeForm(contractId, amount, expiry)));

    public Task<SupervisionAttachmentDto> Attach(SupervisionEntityType owner, int ownerId, string name = "كتاب.pdf", byte[]? data = null, int user = Head) =>
        As(user, new UploadSupervisionAttachmentCommand((int)owner, ownerId, (int)SupervisionAttachmentKind.Letter, null, new BytesUpload(name, data ?? Pdf)));

    /// <summary>مسار ملف محفوظ بمفتاحه في المجلد المؤقت</summary>
    public string PathOf(string key) => Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar));

    public void Dispose()
    {
        _provider.Dispose();
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    // ════════════════════ البدائل ════════════════════

    private sealed class CurrentHttp : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }

    private sealed class SilentPusher : INotificationPusher
    {
        public Task PushAsync(IReadOnlyCollection<Notification> notifications) => Task.CompletedTask;
    }

    /// <summary>العدّاد الحقيقي SQL بقفل السطر، ولا تنفّذه القاعدة في الذاكرة</summary>
    private sealed class MemoryNumbers : ISupervisionNumberService
    {
        private readonly Dictionary<(SupervisionDocumentKind, int), int> _last = [];

        public Task<int> NextAsync(SupervisionDocumentKind kind, int year) =>
            Task.FromResult(_last[(kind, year)] = _last.GetValueOrDefault((kind, year)) + 1);

        public Task<int> NextTenderAsync(int year) => NextAsync(0, year);
    }

    private sealed class SilentPublisher : IDataChangePublisher
    {
        public Task PublishAsync(DataChange change) => Task.CompletedTask;
    }

    internal sealed class BytesUpload(string? name, byte[] data) : IUploadReader
    {
        public async Task<string?> CopyFileToAsync(Stream destination, CancellationToken ct)
        {
            await destination.WriteAsync(data, ct);
            return name;
        }
    }

    /// <summary>RowVersion في الذاكرة لا يولّده المزوّد: يُكتب من المعترض أدناه ويبقى رمز التزامن</summary>
    private sealed class RowVersionModel(ModelCustomizerDependencies dependencies) : ModelCustomizer(dependencies)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);
            foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetDeclaredProperties()).Where(p => p.Name == "RowVersion"))
                property.ValueGenerated = ValueGenerated.Never;
        }
    }

    private sealed class RowVersionStamp : SaveChangesInterceptor
    {
        private long _last;

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            Stamp(eventData.Context!);
            return result;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Stamp(eventData.Context!);
            return ValueTask.FromResult(result);
        }

        private void Stamp(DbContext context)
        {
            foreach (var entry in context.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified).ToList())
                if (entry.Metadata.FindProperty("RowVersion") != null)
                    entry.Property("RowVersion").CurrentValue = BitConverter.GetBytes(Interlocked.Increment(ref _last));
        }
    }
}
