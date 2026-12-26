using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Application.Features.MapLayers;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Upload
{
    /// <summary>
    /// التخطيط وإدارة المشاريع يرفع ملف PDF وملف XML (Primavera P6 أو MS Project)، كلاهما إلزامي قبل التأكيد، بعد اعتماد ضبط الجودة. كل الفحوص قبل استقبال أي بايت، ثم الملف
    /// تدفقاً إلى مجلد المشروع، ويُفحص من محتواه: PDF حقيقي، أو XML من P6 أو MS Project فيه مهام (يُقرأ كما سيُعرض). ملف لكل نوع:
    /// الاستبدال يحدّث السطر، والملف القديم يحذفه منظّف المجلد.
    /// </summary>
    public class UploadStudyScheduleFileCommandHandler : IRequestHandler<UploadStudyScheduleFileCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IFileStore _files;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyScheduleSupport _support;

        public UploadStudyScheduleFileCommandHandler(IStudyProjectService service, IFileStore files, StudyKit kit,
            StudyProjectSupport projects, StudyScheduleSupport support)
        {
            _service = service;
            _files = files;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(UploadStudyScheduleFileCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            StudyRules.Require(viewer, StudyPermissions.UploadSchedule, "يرفع الجدول الزمني لتنفيذ المشروع التخطيط وإدارة المشاريع");
            var kind = StudyScheduleSupport.KindOf(request.Kind);
            var project = await _projects.LoadAsync(request.ProjectId, viewer);
            StudyScheduleRules.EnsureUploadAllowed(project, await _support.HandoverPendingAsync(project.Id), kind);

            string? originalName = null;
            await using var staged = await _files.StageAsync(FileAreas.Studies, $"projects/{project.Id}",
                async (destination, token) => originalName = await request.Upload.CopyFileToAsync(destination, token), ct);
            if (originalName == null || staged.Size == 0) throw new InvalidOperationException("اختر ملفاً غير فارغ");
            var name = MapFileRules.SafeFileName(originalName);

            string contentType, details;
            if (kind == StudyScheduleFileKind.Pdf)
            {
                MapFileRules.Detected? detected;
                await using (var content = staged.OpenRead()) detected = MapFileRules.Detect(content, name);
                if (detected?.ContentType != "application/pdf")
                    throw new InvalidOperationException("ملف الجدول المطبوع يجب أن يكون PDF");
                contentType = detected.ContentType;
                details = $"{name} — {Megabytes(staged.Size)}";
            }
            else
            {
                if (staged.Size > StudyScheduleRules.MaxXmlBytes)
                    throw new InvalidOperationException($"ملف XML أكبر من {StudyScheduleRules.MaxXmlBytes / 1024 / 1024} ميغابايت — صدّر الجدول دون مرفقات أو ملاحظات طويلة");
                StudyScheduleTimelineDto timeline;
                await using (var content = staged.OpenRead()) timeline = ScheduleXml.Parse(content);
                contentType = "application/xml";
                details = $"{name} — {timeline.Format}، {timeline.TaskCount} مهمة" + (timeline.Title is string title ? $" («{title}»)" : string.Empty);
            }

            // الملف أولاً ثم السطر: إن فشل حفظ السطر يُحذف الملف فوراً
            await staged.CommitAsync();
            var file = await _service.GetScheduleFileAsync(project.Id, kind);
            var replaced = file != null;
            file ??= new StudyScheduleFile { ProjectId = project.Id, Kind = kind };
            file.FileName = name;
            file.ContentType = contentType;
            file.Size = staged.Size;
            file.StorageKey = staged.Key;
            file.UploadedByUserId = viewer.Id;
            file.UploadedAt = DateTime.Now;
            try
            {
                await _service.SaveScheduleFileAsync(file);
            }
            catch
            {
                await staged.RevertAsync();
                throw;
            }

            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, replaced ? StudyLogAction.Edited : StudyLogAction.Created,
                $"{(replaced ? "استبدل" : "رفع")} {StudyRules.Name(kind)} للجدول الزمني لتنفيذ المشروع {project.Code}", details);
            return await _projects.DetailAsync(project.Id, viewer);
        }

        private static string Megabytes(long bytes) => $"{Math.Max(0.01m, Math.Round(bytes / 1024m / 1024m, 2))} MB";
    }
}
