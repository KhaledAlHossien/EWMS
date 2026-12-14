using Application.Common;
using Application.Features.CentralStudies.Archives;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Drawings
{
    /// <summary>
    /// تنزيل كل مخططات المشروع بملف ZIP واحد (طلب المستخدم 2026-12-10). يراه من يرى مخططات المشروع ومكتب الطباعة والأرشفة
    /// (حدّ صفحة الأرشفة نفسه: <see cref="StudyArchiveRules.CanView"/>). المحتوى بقرار المستخدم:
    /// كل المخططات إلا المرفوضة، بملفاتها؛ والمعماري بملفات نسخته المطبوعة وحدها (آخر نسخة معتمدة، وإلا آخر نسخة غير مرفوضة) — كما في صفحة الأرشفة.
    /// والأرشيف الكامل (بلا تصفية نوع) يضم تقرير ضبط الجودة المعتمد في مجلد «تقرير ضبط الجودة».
    /// المسار: «النوع/الرقم - الاسم/[Draft-N/]الملف»، والقائمة وحدها هنا؛ الكتابة تدفقاً في <see cref="ZipDownloadWriter"/>.
    /// </summary>
    public class StudyDrawingsZipSupport
    {
        public const string NoFiles = "لا توجد ملفات مخططات لتنزيلها في هذا المشروع";

        private readonly IStudyDrawingService _drawings;
        private readonly IStudyAttachmentService _attachments;
        private readonly StudyArchiveSupport _archive;
        private readonly QualityReports.StudyQualityReportSupport _reports;

        /// <summary>مجلد تقرير ضبط الجودة في الأرشيف الكامل (بلا تصفية نوع)</summary>
        public const string QualityReportFolder = "تقرير ضبط الجودة";

        public StudyDrawingsZipSupport(IStudyDrawingService drawings, IStudyAttachmentService attachments, StudyArchiveSupport archive,
            QualityReports.StudyQualityReportSupport reports)
        {
            _reports = reports;
            _drawings = drawings;
            _attachments = attachments;
            _archive = archive;
        }

        /// <summary>المشروع (403 لمن لا يرى مخططاته) وقائمة الأرشيف؛ 400 إن لم يكن فيه ملف</summary>
        public async Task<(StudyProject Project, ZipDownload Zip)> LoadAsync(int projectId, int? kind, Viewer viewer)
        {
            var drawingKind = ParseKind(kind);
            var project = await _archive.LoadForViewAsync(projectId, viewer);
            var zip = await BuildAsync(project, drawingKind, viewer);
            if (zip.Entries.Count == 0) throw new InvalidOperationException(NoFiles);
            return (project, zip);
        }

        public static DrawingKind? ParseKind(int? kind) =>
            kind is null ? null
            : Enum.IsDefined(typeof(DrawingKind), kind.Value) ? (DrawingKind)kind.Value
            : throw new ArgumentException("نوع مخطط غير معروف");

        public async Task<ZipDownload> BuildAsync(StudyProject project, DrawingKind? kind, Viewer viewer)
        {
            var drawings = (await _drawings.GetByProjectAsync(project.Id, kind))
                .Where(d => d.Status != DrawingStatus.Rejected)
                .OrderBy(d => d.Kind).ThenBy(d => d.DrawingNumber).ThenBy(d => d.Name).ThenBy(d => d.Id)
                .ToList();
            var versions = (await _drawings.GetVersionsOfProjectAsync(project.Id)).ToLookup(v => v.DrawingId);
            var printed = drawings.Where(d => d.Kind == DrawingKind.Architectural)
                .Select(d => StudyArchiveRules.PrintedVersion(versions[d.Id].Where(v => v.Status != DrawingStatus.Rejected)))
                .OfType<ArchitecturalVersion>()
                .ToDictionary(v => v.DrawingId);
            var files = await _attachments.GetFilesForDrawingsAsync(drawings.Select(d => d.Id).ToList(), printed.Values.Select(v => v.Id).ToList());

            var paths = new ZipPaths();
            var entries = new List<ZipDownloadEntry>();
            foreach (var d in drawings)
            {
                var label = string.IsNullOrWhiteSpace(d.DrawingNumber) ? d.Name : $"{d.DrawingNumber} - {d.Name}";
                var folder = $"{ZipPaths.Segment(StudyRules.Name(d.Kind))}/{ZipPaths.Segment(label, $"مخطط {d.Id}")}";
                foreach (var f in files.Where(f => f.DrawingId == d.Id))
                    entries.Add(Entry(paths, folder, f));

                if (!printed.TryGetValue(d.Id, out var version)) continue;
                var versionFolder = StudyRules.VersionLabel(version.VersionNumber)
                                    + (version.Status == DrawingStatus.Approved ? string.Empty : $" ({StudyRules.Name(version.Status)})");
                foreach (var f in files.Where(f => f.VersionId == version.Id))
                    entries.Add(Entry(paths, $"{folder}/{ZipPaths.Segment(versionFolder)}", f));
            }

            // تقرير ضبط الجودة الذي اعتُمدت به الجودة يُؤرشف مع المخططات (2026-12-10) — في الأرشيف الكامل، لا عند تصفية نوع مخطط
            var report = kind == null ? await _reports.CurrentAsync(project) : null;
            if (report != null)
                entries.Add(new ZipDownloadEntry(
                    paths.Unique($"{QualityReportFolder}/{ZipPaths.Segment(Path.GetFileName(report.FileName.Replace('\\', '/')), "تقرير ضبط الجودة.pdf")}"),
                    report.StorageKey, report.Size, report.UploadedAt));

            var scope = kind is DrawingKind k ? $"مخططات {StudyRules.Name(k)}" : "مخططات المشروع";
            return new ZipDownload
            {
                FileName = $"{ZipPaths.Segment(project.Code, $"مشروع {project.Id}")} - {scope}.zip",
                Entries = entries,
                ReadmeLines =
                [
                    $"{scope}: {project.Code} — {project.Name}",
                    $"نزّلها: {viewer.User.FullName} في {DateTime.Now:yyyy-MM-dd HH:mm}",
                    "يشمل كل المخططات عدا المرفوضة؛ والمخطط المعماري بملفات نسخته المطبوعة (آخر نسخة معتمدة، وإلا آخر نسخة)"
                        + (kind == null ? "، وتقرير ضبط الجودة المعتمد." : "."),
                    kind == null
                        ? (report != null ? $"تقرير ضبط الجودة: {report.FileName} (رُفع {report.UploadedAt:yyyy-MM-dd})" : "تقرير ضبط الجودة: لا يوجد (مشروع سبق التقرير الإلزامي أو لم يُرفع بعد)")
                        : "تقرير ضبط الجودة في الأرشيف الكامل فقط (بلا تصفية نوع مخطط).",
                    $"حالة المخططات وقت التنزيل: {string.Join("، ", drawings.Select(d => $"{d.DrawingNumber} {StudyRules.Name(d.Status)}".Trim()))}"
                ]
            };
        }

        private static ZipDownloadEntry Entry(ZipPaths paths, string folder, StudyDrawingFileRow file) =>
            new(paths.Unique($"{folder}/{ZipPaths.Segment(Path.GetFileName(file.FileName.Replace('\\', '/')), $"ملف {file.Id}")}"),
                file.StorageKey, file.Size, file.UploadedAt);
    }
}
