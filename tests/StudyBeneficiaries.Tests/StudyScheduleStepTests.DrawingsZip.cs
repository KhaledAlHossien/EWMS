using System.IO.Compression;
using System.Security.Claims;
using System.Text;
using Application.Common;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Drawings;
using Application.Features.CentralStudies.Drawings.Queries.DownloadZip;
using Application.Features.CentralStudies.Drawings.Queries.ZipLink;
using Application.Interfaces.Common;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Identity;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Repositories.CentralStudies;
using Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// تنزيل كل مخططات المشروع بملف ZIP (2026-12-10): المحتوى (عدا المرفوض، والمعماري بنسخته المطبوعة)، والكتابة تدفقاً غير متزامن،
/// ورابط التنزيل قصير العمر المقيّد بالمستخدم وجلسته.
/// </summary>
public sealed partial class StudyScheduleStepTests
{
    [Fact]
    public async Task The_drawings_zip_holds_every_drawing_file_and_is_written_without_sync_io()
    {
        AddDrawings();
        AddRejectedDrawing();
        // ملفات على القرص، إلا الـ DWG: يُذكر في «اقرأني.txt» بدل أن يفشل الأرشيف
        foreach (var a in _db.StudyAttachments.Where(a => a.Id != 2)) WriteFile(a.StorageKey, $"محتوى {a.FileName}");

        var zip = await Zip(Archivist);
        Assert.Equal("P1 - مخططات المشروع.zip", zip.FileName);
        // المعماري بنسخته المعتمدة Draft-1 لا Draft-2 قيد الإعداد، والمرفوض غائب
        Assert.Equal(
        [
            "معماري/A-01 - المعماري/Draft-1/معماري-1.pdf",
            "إنشائي/S-01 - الإنشائي/إنشائي.pdf",
            "إنشائي/S-01 - الإنشائي/إنشائي.dwg"
        ], zip.Entries.Select(e => e.Path));
        Assert.Equal("نزّل كل مخططات المشروع مضغوطة", _db.StudyActivityLogs.Single(l => l.Action == StudyLogAction.Downloaded).Title);

        using var output = new AsyncOnlyStream();
        var missing = await ZipDownloadWriter.WriteAsync(zip, output, _files, default);
        Assert.Equal(["إنشائي/S-01 - الإنشائي/إنشائي.dwg"], missing);

        using var archive = new ZipArchive(new MemoryStream(output.ToArray()), ZipArchiveMode.Read);
        Assert.Equal(["معماري/A-01 - المعماري/Draft-1/معماري-1.pdf", "إنشائي/S-01 - الإنشائي/إنشائي.pdf", ZipDownloadWriter.ReadmeName],
            archive.Entries.Select(e => e.FullName));
        Assert.Equal("محتوى إنشائي.pdf", Read(archive.GetEntry("إنشائي/S-01 - الإنشائي/إنشائي.pdf")!));
        var readme = Read(archive.GetEntry(ZipDownloadWriter.ReadmeName)!);
        Assert.Contains("P1 — تأهيل مدرسة", readme);
        Assert.Contains("عدد الملفات: 2", readme);
        Assert.Contains("- إنشائي/S-01 - الإنشائي/إنشائي.dwg", readme);
    }

    [Fact]
    public async Task Big_files_stream_through_without_being_held_in_memory()
    {
        AddDrawings();
        var big = new byte[3 * 1024 * 1024];
        new Random(7).NextBytes(big);
        foreach (var a in _db.StudyAttachments)
        {
            var path = Path.Combine(_root, a.StorageKey);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, big);
        }

        using var output = new AsyncOnlyStream();
        await ZipDownloadWriter.WriteAsync(await Zip(Archivist), output, _files, default);
        // كل كتابة إلى الاستجابة قطعة صغيرة: المحتوى لم يتجمّع في الذاكرة (القطعة 80 KB + سجلات قصيرة)
        Assert.True(output.LargestWrite <= 128 * 1024, $"largest write {output.LargestWrite}");
        using var archive = new ZipArchive(new MemoryStream(output.ToArray()), ZipArchiveMode.Read);
        using var copy = new MemoryStream();
        archive.GetEntry("إنشائي/S-01 - الإنشائي/إنشائي.dwg")!.Open().CopyTo(copy);
        Assert.Equal(big, copy.ToArray());
        Assert.Equal(big.Length, archive.GetEntry("إنشائي/S-01 - الإنشائي/إنشائي.dwg")!.CompressedLength);
    }

    [Fact]
    public async Task The_zip_can_hold_one_kind_and_is_refused_without_files_or_rights()
    {
        AddDrawings();

        var structural = await Zip(Archivist, (int)DrawingKind.Structural);
        Assert.Equal("P1 - مخططات إنشائي.zip", structural.FileName);
        Assert.All(structural.Entries, e => Assert.StartsWith("إنشائي/", e.Path));
        await Assert.ThrowsAsync<ArgumentException>(() => Zip(Archivist, 99));

        // من يرى المشروع ولا يرى مخططاته، ومن فرع آخر: 403
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Zip(Architect));
        _db.Branches.Add(new Branch { Id = 6, Name = "فرع آخر" });
        _db.StudyProjects.Single(p => p.Id == Project).BranchId = 6;
        _db.SaveChanges();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Zip(Archivist));
        _db.StudyProjects.Single(p => p.Id == Project).BranchId = 5;
        _db.SaveChanges();

        // لا ملفات (نوع بلا مخططات): 400 برسالة واضحة تظهر في الصفحة قبل التنزيل
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Link(Archivist, (int)DrawingKind.Mep));
        Assert.Equal(StudyDrawingsZipSupport.NoFiles, error.Message);

        // رمز لمستخدم آخر أو لغرض آخر لا يفتح الملف
        var stranger = new DownloadTicket(ProjectManager, "s", DownloadPurposes.StudyDrawingsZip, Project, null);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Download(Archivist, stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Download(Archivist, stranger with { UserId = Archivist, Purpose = "other" }));
    }

    [Fact]
    public async Task A_download_link_is_bound_to_its_user_session_and_lifetime()
    {
        AddDrawings();
        _db.UserTokens.Add(new UserToken { UserId = Archivist, TokenHash = "session-a", ExpiresAt = DateTime.UtcNow.AddHours(1) });
        _db.SaveChanges();
        var clock = new ManualClock();
        var tokens = new DownloadTokenService(Http(Archivist, "session-a"), new SingleDbScopes(_db), clock);

        var link = await Link(Archivist, null, tokens);
        Assert.StartsWith(GetStudyDrawingsZipLinkQueryHandler.DownloadPath + "?token=", link.Url);
        Assert.Equal(3, link.FileCount);
        Assert.Equal(30, link.TotalSize);
        var token = Uri.UnescapeDataString(link.Url[(link.Url.IndexOf('=') + 1)..]);

        var ticket = await tokens.ValidateAsync(token);
        Assert.Equal(new DownloadTicket(Archivist, "session-a", DownloadPurposes.StudyDrawingsZip, Project, null), ticket);
        Assert.Equal(3, (await Download(Archivist, ticket!)).Entries.Count);

        // تلاعب بحرف واحد، أو رمز من خادم آخر (مفتاح آخر): مرفوض
        Assert.Null(await tokens.ValidateAsync(token[..^2] + (token[^2] == 'A' ? "B" : "A") + token[^1]));
        Assert.Null(await new DownloadTokenService(Http(Archivist, "session-a"), new SingleDbScopes(_db), clock).ValidateAsync(token));
        Assert.Null(await tokens.ValidateAsync("not-a-token"));

        // بعد دقيقتين ينتهي
        clock.Advance(tokens.Lifetime + TimeSpan.FromSeconds(1));
        Assert.Null(await tokens.ValidateAsync(token));

        // إبطال الجلسة (خروج) أو تعطيل الحساب يبطل روابطها
        clock.Reset();
        Assert.NotNull(await tokens.ValidateAsync(token));
        _db.UserTokens.Single(t => t.TokenHash == "session-a").IsRevoked = true;
        _db.SaveChanges();
        Assert.Null(await tokens.ValidateAsync(token));
        _db.UserTokens.Single(t => t.TokenHash == "session-a").IsRevoked = false;
        _db.Users.Single(u => u.Id == Archivist).IsActive = false;
        _db.SaveChanges();
        Assert.Null(await tokens.ValidateAsync(token));

        // بلا جلسة مصادقة لا يُصدر رابط
        Assert.Throws<UnauthorizedAccessException>(() =>
            new DownloadTokenService(new HttpContextAccessor { HttpContext = new DefaultHttpContext() }, new SingleDbScopes(_db), clock)
                .Issue(DownloadPurposes.StudyDrawingsZip, Project));
    }

    [Fact]
    public void Zip_paths_are_safe_and_unique()
    {
        Assert.Equal("A_B_C", ZipPaths.Segment("A/B:C"));
        Assert.Equal("_", ZipPaths.Segment(" .. "));
        Assert.Equal("بديل", ZipPaths.Segment(null, "بديل"));
        var long_ = ZipPaths.Segment(new string('م', 120) + ".pdf");
        Assert.Equal(80, long_.Length);
        Assert.EndsWith(".pdf", long_);

        var paths = new ZipPaths();
        Assert.Equal("a/x.pdf", paths.Unique("a/x.pdf"));
        Assert.Equal("a/x (2).pdf", paths.Unique("a/x.pdf"));
        Assert.Equal("A/X (3).PDF", paths.Unique("A/X.PDF"));   // بلا تمييز لحالة الأحرف (ويندوز)
        Assert.Equal("b/x.pdf", paths.Unique("b/x.pdf"));
    }

    private void AddRejectedDrawing()
    {
        _db.ProjectDrawings.Add(new InteriorDrawing
        {
            Id = 52,
            ProjectId = Project,
            DepartmentId = Architecture,
            PreparedByUserId = Architect,
            Name = "الداخلي",
            DrawingNumber = "I-01",
            DrawingDate = DateTime.Today,
            Status = DrawingStatus.Rejected,
            CreatedAt = DateTime.Now
        });
        _db.StudyAttachments.Add(new StudyAttachment
        {
            Id = 5,
            DrawingId = 52,
            AttachmentTypeId = 1,
            UploadedByUserId = Architect,
            FileName = "داخلي.pdf",
            ContentType = "application/pdf",
            Size = 10,
            StorageKey = $"studies/projects/{Project}/{5:D32}",
            UploadedAt = DateTime.Now
        });
        _db.SaveChanges();
    }

    private void WriteFile(string key, string text)
    {
        var path = Path.Combine(_root, key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    [Fact]
    public async Task The_full_zip_holds_the_approved_quality_report()
    {
        AddDrawings();
        var referredAt = new DateTime(2026, 12, 1, 9, 0, 0);
        var project = _db.StudyProjects.Single(p => p.Id == Project);
        project.QualityReferredAt = referredAt;
        _db.StudyQualityReports.AddRange(
            new StudyQualityReport
            {
                ProjectId = Project,
                ReferredAt = referredAt.AddDays(-5),
                FileName = "قديم.pdf",
                ContentType = "application/pdf",
                Size = 10,
                StorageKey = "studies/projects/1/" + new string('a', 32),
                UploadedByUserId = Archivist,
                UploadedAt = referredAt.AddDays(-4)
            },
            new StudyQualityReport
            {
                ProjectId = Project,
                ReferredAt = referredAt,
                FileName = "تقرير الجودة.pdf",
                ContentType = "application/pdf",
                Size = 10,
                StorageKey = "studies/projects/1/" + new string('b', 32),
                UploadedByUserId = Archivist,
                UploadedAt = referredAt.AddDays(1)
            });
        _db.SaveChanges();

        // الأرشيف الكامل: تقرير الجولة المعتمدة وحده (لا تقرير الجولة السابقة)، وآخر الملفات
        var zip = await Zip(Archivist);
        Assert.Equal($"{StudyDrawingsZipSupport.QualityReportFolder}/تقرير الجودة.pdf", zip.Entries.Last().Path);
        Assert.Single(zip.Entries, e => e.Path.StartsWith(StudyDrawingsZipSupport.QualityReportFolder));
        Assert.Contains(zip.ReadmeLines, l => l.Contains("تقرير الجودة.pdf"));
        // تصفية نوع مخطط: بلا تقرير
        Assert.DoesNotContain((await Zip(Archivist, (int)DrawingKind.Structural)).Entries, e => e.Path.StartsWith(StudyDrawingsZipSupport.QualityReportFolder));
    }

    private static string Read(ZipArchiveEntry entry)
    {
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private StudyDrawingsZipSupport ZipSupport(StudyKit kit) =>
        new(new StudyDrawingService(_db), new StudyAttachmentService(_db), ArchiveSupport(kit),
            new Application.Features.CentralStudies.QualityReports.StudyQualityReportSupport(new StudyProjectService(_db), kit));

    private Task<ZipDownload> Zip(int user, int? kind = null) =>
        Download(user, new DownloadTicket(user, "s", DownloadPurposes.StudyDrawingsZip, Project, kind?.ToString()));

    private async Task<ZipDownload> Download(int user, DownloadTicket ticket)
    {
        var kit = Kit(user);
        return await new GetStudyDrawingsZipQueryHandler(kit, ZipSupport(kit)).Handle(new GetStudyDrawingsZipQuery(ticket), default);
    }

    private async Task<Application.DTOs.Response.Common.DownloadLinkDto> Link(int user, int? kind, IDownloadTokenService? tokens = null)
    {
        var kit = Kit(user);
        // HttpContextAccessor مشترك (AsyncLocal): Kit يضع سياقاً بلا بصمة جلسة، فيُعاد سياق الطلب بجلسته
        Http(user, "session-a");
        tokens ??= new DownloadTokenService(Http(user, "session-a"), new SingleDbScopes(_db));
        return await new GetStudyDrawingsZipLinkQueryHandler(kit, ZipSupport(kit), tokens).Handle(new GetStudyDrawingsZipLinkQuery(Project, kind), default);
    }

    private static HttpContextAccessor Http(int user, string session) => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, user.ToString()), new(TokenHash.ClaimType, session)], "test"))
        }
    };

    /// <summary>تدفق كاستجابة Kestrel: غير قابل للتنقل، ويرفض الكتابة المتزامنة</summary>
    private sealed class AsyncOnlyStream : Stream
    {
        private readonly MemoryStream _inner = new();
        public byte[] ToArray() => _inner.ToArray();
        public int LargestWrite { get; private set; }
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override Task FlushAsync(CancellationToken ct) => Task.CompletedTask;
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new InvalidOperationException("Synchronous write");
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default)
        {
            LargestWrite = Math.Max(LargestWrite, buffer.Length);
            return _inner.WriteAsync(buffer, ct);
        }
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct) => WriteAsync(buffer.AsMemory(offset, count), ct).AsTask();
    }

    private sealed class ManualClock : TimeProvider
    {
        private readonly DateTimeOffset _start = DateTimeOffset.UtcNow;
        private TimeSpan _offset;
        public void Advance(TimeSpan by) => _offset += by;
        public void Reset() => _offset = TimeSpan.Zero;
        public override DateTimeOffset GetUtcNow() => _start + _offset;
    }

    /// <summary>نطاق يعيد قاعدة الاختبار نفسها (DownloadTokenService يقرأ الجلسات بنطاق مستقل)</summary>
    private sealed class SingleDbScopes(Infrastructure.Persistence.Data.DataContext db) : IServiceScopeFactory, IServiceScope, IServiceProvider
    {
        public IServiceScope CreateScope() => this;
        public IServiceProvider ServiceProvider => this;
        public object? GetService(Type serviceType) => serviceType == typeof(Infrastructure.Persistence.Data.DataContext) ? db : null;
        public void Dispose() { }
    }
}
