using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Stages;
using Application.Features.MapLayers;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.QualityReports.Commands.Upload
{
    /// <summary>
    /// المكلَّف بمهمة «رفع تقرير ضبط الجودة» يرفع التقرير PDF (2026-12-10): كل الفحوص قبل استقبال أي بايت، ثم الملف تدفقاً إلى مجلد المشروع،
    /// ويُفحص من محتواه. سطر لكل جولة إحالة — الاستبدال في الجولة يحدّث سطرها، والملف القديم يحذفه منظّف المجلد.
    /// الرفع يكمل المهمة (100%) ويجعل المرحلة جارية إن لم تبدأ؛ إغلاق المرحلة يبقى لقسم ضبط الجودة.
    /// </summary>
    public class UploadStudyQualityReportCommandHandler : IRequestHandler<UploadStudyQualityReportCommand, StageTaskDto>
    {
        private readonly IStudyStageService _stages;
        private readonly IStudyProjectService _projects;
        private readonly IFileStore _files;
        private readonly StudyKit _kit;
        private readonly StudyStageSupport _support;
        private readonly StudyQualityReportSupport _reports;

        public UploadStudyQualityReportCommandHandler(IStudyStageService stages, IStudyProjectService projects, IFileStore files, StudyKit kit,
            StudyStageSupport support, StudyQualityReportSupport reports)
        {
            _stages = stages;
            _projects = projects;
            _files = files;
            _kit = kit;
            _support = support;
            _reports = reports;
        }

        public async Task<StageTaskDto> Handle(UploadStudyQualityReportCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var task = await _stages.GetTaskAsync(request.TaskId) ?? throw new KeyNotFoundException("المهمة غير موجودة");
            var project = task.Stage.Project;
            StudyRules.EnsureInScope(viewer, project.BranchId);
            if (!task.IsQualityReport) throw new InvalidOperationException(StudyQualityReportRules.NotReportTask);
            if (!StudyStageSupport.IsTarget(viewer, task) || !viewer.Has(StudyPermissions.UpdateTaskProgress))
                throw new UnauthorizedAccessException("يرفع تقرير ضبط الجودة المكلَّف بمهمته");
            if (StudyQualityReportRules.UploadProblem(project, task.Stage) is string problem) throw new InvalidOperationException(problem);
            var referredAt = project.QualityReferredAt!.Value;

            string? originalName = null;
            await using var staged = await _files.StageAsync(FileAreas.Studies, $"projects/{project.Id}",
                async (destination, token) => originalName = await request.Upload.CopyFileToAsync(destination, token), ct);
            if (originalName == null || staged.Size == 0) throw new InvalidOperationException("اختر ملفاً غير فارغ");
            var name = MapFileRules.SafeFileName(originalName);
            MapFileRules.Detected? detected;
            await using (var content = staged.OpenRead()) detected = MapFileRules.Detect(content, name);
            if (detected?.ContentType != "application/pdf") throw new InvalidOperationException(StudyQualityReportRules.OnlyPdf);

            // الملف أولاً ثم السطر والمهمة في حفظ واحد: إن فشل الحفظ يُحذف الملف فوراً
            await staged.CommitAsync();
            var now = DateTime.Now;
            var report = await _projects.GetQualityReportAsync(project.Id, referredAt);
            var replaced = report != null;
            report ??= new StudyQualityReport { ProjectId = project.Id, ReferredAt = referredAt };
            report.FileName = name;
            report.ContentType = detected.ContentType;
            report.Size = staged.Size;
            report.StorageKey = staged.Key;
            report.UploadedByUserId = viewer.Id;
            report.UploadedAt = now;

            task.Progress = 100;
            task.Status = StudyTaskStatus.Done;
            task.ActualStartDate ??= DateTime.Today;
            task.ActualEndDate ??= DateTime.Today;
            task.UpdatedAt = now;
            if (task.Stage.Status == StudyStageStatus.NotStarted)
            {
                task.Stage.Status = StudyStageStatus.InProgress;
                task.Stage.ActualStartDate ??= DateTime.Today;
            }
            try
            {
                await _projects.SaveQualityReportAsync(report);
            }
            catch
            {
                await staged.RevertAsync();
                throw;
            }

            await _kit.LogAsync(project.RequestId, StudyEntityType.Task, task.Id, replaced ? StudyLogAction.Edited : StudyLogAction.Created,
                $"{(replaced ? "استبدل" : "رفع")} تقرير ضبط الجودة للمشروع {project.Code}", $"{name} — {Megabytes(staged.Size)}");
            // قسم ضبط الجودة يغلق المرحلة ويعتمد الخطوة
            await _kit.NotifyHoldersAsync(StudyPermissions.SignAsQualityControl, project.BranchId, null,
                replaced ? "استُبدل تقرير ضبط الجودة" : "رُفع تقرير ضبط الجودة",
                $"{(replaced ? "استُبدل" : "رُفع")} تقرير ضبط الجودة للمشروع {project.Code} — {project.Name}: أغلق مرحلته ثم اعتمد الخطوة أو أعد المشروع إلى الأقسام",
                StudyEntityType.Project, project.Id);
            await _kit.NotifyProjectFollowersAsync(project, replaced ? "استُبدل تقرير ضبط الجودة" : "رُفع تقرير ضبط الجودة",
                replaced ? "استُبدل تقرير ضبط الجودة" : "رُفع تقرير ضبط الجودة");
            return await _support.TaskDetailAsync(task.Id, viewer);
        }

        private static string Megabytes(long bytes) => $"{Math.Max(0.01m, Math.Round(bytes / 1024m / 1024m, 2))} MB";
    }
}
