using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.QualityReports
{
    /// <summary>
    /// مرحلة «تقرير ضبط الجودة» الإلزامية ومهمة رفع التقرير (2026-12-10، طلب المستخدم) — مصدر واحد للقواعد:
    /// تُنشأ المرحلة ومهمتها عند إحالة المشروع إلى ضبط الجودة، ويُعاد فتحهما في كل إحالة جديدة فيُطلب تقرير جديد.
    /// المهمة تكتمل برفع التقرير PDF فقط، والمرحلة لا تُحذف ولا يتغير اسمها؛ يضيف قسم الجودة ما شاء من مراحل ومهام غيرها.
    /// </summary>
    public static class StudyQualityReportRules
    {
        public const string StageName = "تقرير ضبط الجودة";
        public const string TaskTitle = "رفع تقرير ضبط الجودة";
        public const string TaskDescription = "ارفع تقرير ضبط الجودة ملفاً بصيغة PDF — تكتمل المهمة برفعه";

        public const string NeedsReport = "تكتمل مهمة «رفع تقرير ضبط الجودة» برفع التقرير بصيغة PDF";
        public const string MissingForApproval = "ارفع تقرير ضبط الجودة (PDF) في مرحلته الإلزامية قبل اعتماد الخطوة";
        public const string StageCannotBeDeleted = "مرحلة «تقرير ضبط الجودة» إلزامية — لا تُحذف";
        public const string StageNameFixed = "اسم مرحلة «تقرير ضبط الجودة» الإلزامية ثابت";
        public const string TaskCannotBeDeleted = "مهمة «رفع تقرير ضبط الجودة» إلزامية — لا تُحذف";
        public const string TaskTitleFixed = "عنوان مهمة «رفع تقرير ضبط الجودة» الإلزامية ثابت";
        public const string NotReportTask = "ليست مهمة رفع تقرير ضبط الجودة";
        public const string OnlyPdf = "تقرير ضبط الجودة يجب أن يكون ملف PDF";

        /// <summary>
        /// يجهّز جولة الجودة على المشروع المحمَّل بمراحله ومهامها (يحفظه حفظ المشروع التالي): المرحلة الإلزامية تُنشأ آخر المراحل،
        /// أو — إن وُجدت من جولة سابقة — يُعاد فتحها وتُنقل إلى آخر المراحل (المغلقة تبقى قبل المفتوحة) وتُصفَّر مهمتها.
        /// المهمة تُسند إلى قسم ضبط الجودة؛ رئيسه يعيد إسنادها إلى مكتب أو عضو إن شاء.
        /// </summary>
        /// <param name="qualityDepartments">أقسام ضبط الجودة في فرع الدراسة (واحد على الأقل — الإحالة تتحقق قبلها)</param>
        public static (ProjectStage Stage, StageTask Task, bool Created) PrepareRound(StudyProject project,
            IReadOnlyCollection<int> qualityDepartments, int actorId, DateTime now)
        {
            if (qualityDepartments.Count == 0) throw new InvalidOperationException("لا قسم لضبط الجودة في فرع الدراسة");
            var department = qualityDepartments.Min();
            var lastOrder = project.Stages.Count == 0 ? 0 : project.Stages.Max(s => s.SortOrder);
            var stage = project.Stages.FirstOrDefault(s => s.IsQualityReport);
            var created = stage == null;
            if (stage == null)
            {
                stage = new ProjectStage
                {
                    ProjectId = project.Id,
                    Name = UniqueName(project.Stages),
                    LinkedDocument = StudyLinkedDocument.None,
                    IsQualityControl = true,
                    IsQualityReport = true,
                    ProjectVersion = project.Version,
                    SortOrder = lastOrder + 1,
                    Weight = 0,
                    ResponsibleDepartmentId = department,
                    Status = StudyStageStatus.NotStarted
                };
                project.Stages.Add(stage);
            }
            else
            {
                if (stage.ResponsibleDepartmentId is not int current || !qualityDepartments.Contains(current))
                    stage.ResponsibleDepartmentId = department;
                // أول جولة جودة في إصدار جديد: المرحلة منه، بوزن صفر كما أُنشئت (وزن سابق لا يتجاوز به سقف الإصدار)
                if (stage.ProjectVersion != project.Version)
                {
                    stage.ProjectVersion = project.Version;
                    stage.Weight = 0;
                }
                stage.Status = StudyStageStatus.NotStarted;
                stage.ClosedByUserId = null;
                stage.ClosedBy = null;
                stage.ClosedAt = null;
                stage.ActualStartDate = null;
                stage.ActualEndDate = null;
                if (project.Stages.Any(s => s != stage && s.SortOrder >= stage.SortOrder)) stage.SortOrder = lastOrder + 1;
            }

            var task = stage.Tasks.FirstOrDefault(t => t.IsQualityReport);
            if (task == null)
            {
                task = new StageTask
                {
                    TargetType = StudyTaskTarget.Department,
                    DepartmentId = stage.ResponsibleDepartmentId,
                    AssignedByUserId = actorId,
                    Title = TaskTitle,
                    Description = TaskDescription,
                    Weight = 100,
                    Progress = 0,
                    Status = StudyTaskStatus.NotStarted,
                    IsQualityReport = true,
                    CreatedAt = now
                };
                stage.Tasks.Add(task);
            }
            else
            {
                task.Progress = 0;
                task.Status = StudyTaskStatus.NotStarted;
                task.ActualStartDate = null;
                task.ActualEndDate = null;
                task.UpdatedAt = now;
            }
            return (stage, task, created);
        }

        /// <summary>اسم المرحلة الثابت، أو — إن سبق اسمها مرحلةً أخرى في المشروع — بلاحقة «(إلزامية)» ثم رقم</summary>
        public static string UniqueName(IEnumerable<ProjectStage> stages)
        {
            var names = stages.Select(s => s.Name.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (!names.Contains(StageName)) return StageName;
            var name = $"{StageName} (إلزامية)";
            for (var i = 2; names.Contains(name); i++) name = $"{StageName} (إلزامية {i})";
            return name;
        }

        /// <summary>رفع التقرير أو استبداله: المكلَّف بالمهمة، والمشروع جارٍ عند ضبط الجودة بعد إحالة، ومرحلته مفتوحة</summary>
        public static bool CanUpload(bool isTarget, bool hasProgressPermission, StudyProject project, ProjectStage stage) =>
            UploadProblem(project, stage) == null && isTarget && hasProgressPermission;

        /// <summary>سبب منع الرفع من حالة المشروع والمرحلة (400)، أو null</summary>
        public static string? UploadProblem(StudyProject project, ProjectStage stage)
        {
            if (project.Status != StudyProjectStatus.Running) return "يُرفع تقرير ضبط الجودة لمشروع جارٍ فقط";
            if (project.QualityPhase != StudyQualityPhase.QualityControl || project.QualityReferredAt == null)
                return "يُرفع تقرير ضبط الجودة والمشروع عند ضبط الجودة";
            if (StudyRules.AwaitingBranchHeadQuality(project))
                return "اعتمد ضبط الجودة المشروع وهو بانتظار توقيع رئيس الفرع — لا يُستبدل التقرير حتى يوقّع أو يعيده";
            if (stage.Status == StudyStageStatus.Closed) return "مرحلة «تقرير ضبط الجودة» مغلقة — أعد فتحها لاستبدال التقرير";
            return null;
        }

        /// <summary>تحديث إنجاز مهمة التقرير يدوياً: كل نسبة دون الإنجاز مسموحة، والإنجاز (100% أو «منجزة») بتقرير الجولة فقط</summary>
        public static void EnsureProgressAllowed(StageTask task, StudyTaskStatus status, decimal progress, bool hasCurrentReport)
        {
            if (task.IsQualityReport && !hasCurrentReport && (status == StudyTaskStatus.Done || progress >= 100))
                throw new InvalidOperationException(NeedsReport);
        }
    }
}
