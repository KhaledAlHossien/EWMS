using Application.Common;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Projects
{
    /// <summary>
    /// إنشاء المشروع من أمر بدء معتمد — مصدر واحد للإنشاء اليدوي (StudyProjects/Create) وللإنشاء التلقائي عند اعتماد أمر البدء
    /// (قرار المستخدم 2026-12-20: بعد توقيع رئيس الفرع لا يعود الأمر إلى إدارة المشاريع لتنشئ المشروع).
    /// </summary>
    public class StudyProjectCreator
    {
        private readonly IStudyProjectService _service;
        private readonly IStudyStartOrderService _startOrders;
        private readonly IStudyAssignmentService _assignments;
        private readonly IStudyDiwanTransactionService _diwan;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;

        public StudyProjectCreator(IStudyProjectService service, IStudyStartOrderService startOrders, IStudyAssignmentService assignments,
            IStudyDiwanTransactionService diwan, StudyKit kit, StudyProjectSupport support)
        {
            _service = service;
            _startOrders = startOrders;
            _assignments = assignments;
            _diwan = diwan;
            _kit = kit;
            _support = support;
        }

        public record Spec(string? Code, string Name, DateTime PlannedStartDate, DateTime PlannedEndDate, DateTime? ActualStartDate);

        public async Task<StudyStartOrder> LoadOrderAsync(int startOrderId) =>
            await _startOrders.GetByIdAsync(startOrderId) ?? throw new KeyNotFoundException("أمر البدء غير موجود");

        public async Task EnsureCreatableAsync(StudyStartOrder order)
        {
            StudyRules.EnsureApproved(order.Status, "أمر البدء");
            if (await _service.ExistsForStartOrderAsync(order.Id))
                throw new InvalidOperationException("لأمر البدء مشروع مسبقاً — مشروع واحد لكل أمر");
        }

        /// <summary>ما يُنشأ به المشروع تلقائياً: اسمه من أمر البدء (أو من الجهة المستفيدة لأمر أقدم بلا اسم) وتواريخه من مدة الدراسة فيه</summary>
        public static Spec AutoSpec(StudyStartOrder order) => new(null,
            StudyRules.Clean(order.ProjectName) ?? StudyRules.DefaultProjectName(order.Response.Assignment.Request),
            order.StudyStartDate, order.StudyDeadline, order.StudyStartDate);

        /// <summary>ينشئ المشروع ويُعلم القسم المختص والمتابعين. أي مانع = InvalidOperationException برسالة عربية</summary>
        public async Task<StudyProject> CreateAsync(StudyStartOrder order, Viewer viewer, Spec spec, bool automatic)
        {
            var assignment = order.Response.Assignment;
            var studyRequest = assignment.Request;
            var regional = StudyRules.IsRegional(studyRequest);
            // المدير من خارج النظام (اسم) لا يُقارن برؤساء التنسيق
            if (regional && order.ProjectManagerUserId is int orderManager)
                await _support.CoordinationManagerAsync(studyRequest.BranchId, orderManager, viewer);

            // الكود يُنسخ من التكليف، ويُطلب في الإنشاء اليدوي إن خلا التكليف منه
            var code = assignment.ProjectCode ?? StudyRules.Clean(spec.Code)
                ?? throw new InvalidOperationException("لا كود مشروع في التكليف — اكتب كود المشروع");
            if (assignment.ProjectCode == null && await _assignments.ProjectCodeExistsAsync(code, assignment.Id))
                throw new InvalidOperationException("كود المشروع مستخدم في تكليف أو مشروع آخر");
            if (await _service.CodeExistsAsync(code))
                throw new InvalidOperationException("كود المشروع مستخدم في مشروع آخر");
            if (spec.PlannedEndDate.Date < spec.PlannedStartDate.Date)
                throw new InvalidOperationException("نهاية الدراسة المخططة لا تسبق بدايتها");

            var now = DateTime.Now;
            var project = new StudyProject
            {
                RequestId = studyRequest.Id,
                StartOrderId = order.Id,
                BranchId = studyRequest.BranchId,
                SiteId = studyRequest.SiteId,   // يُنسخ من الطلب (للخريطة)
                // المدير من أمر البدء: موظف أو اسم من خارج النظام ثم يستقل عنه
                ManagerUserId = order.ProjectManagerUserId,
                ExternalManagerName = order.ExternalManagerName,
                CreatedByUserId = viewer.Id,
                Code = code,
                Name = spec.Name.Trim(),
                PlannedStartDate = spec.PlannedStartDate.Date,
                PlannedEndDate = spec.PlannedEndDate.Date,
                ActualStartDate = (spec.ActualStartDate ?? order.StudyStartDate).Date,
                Status = StudyProjectStatus.Running,
                QualityPhase = StudyQualityPhase.Execution,   // ضبط الجودة خطوة إلزامية بعد عمل الأقسام
                Version = 1,
                CreatedAt = now
            };

            // مراحل المستندات وحدها، مغلقة وتواريخها من المستند، بترتيب السلسلة (لا أنواع مراحل ثابتة — قرار المستخدم 2026-12-01:
            // المشاريع لا تتشابه). مراحل العمل يضيفها بعدها من يدير خطة المشروع بحسب مساره. معاملة الديوان إن وُجدت (الأوامر الأقدم بلا معاملة).
            var diwan = order.DiwanTransactionId is int diwanId ? await _diwan.GetByIdAsync(diwanId) : null;
            var sortOrder = 0;
            foreach (var document in StudyRules.DocumentStages)
            {
                (DateTime Start, DateTime End)? dates = document switch
                {
                    StudyLinkedDocument.Request => (studyRequest.RequestDate, (studyRequest.UpdatedAt ?? studyRequest.CreatedAt).Date),
                    StudyLinkedDocument.Assignment => (assignment.AssignmentDate, (assignment.UpdatedAt ?? assignment.CreatedAt).Date),
                    StudyLinkedDocument.Response => (order.Response.ResponseDate, (order.Response.UpdatedAt ?? order.Response.CreatedAt).Date),
                    // من أول إرسال إلى الديوان المركزي حتى ردّه الأخير (الجولات تبدّل تاريخ الإرسال في المعاملة)
                    StudyLinkedDocument.Diwan when diwan != null => (
                        diwan.Rounds.Count > 0 ? diwan.Rounds.Min(r => r.DispatchDate) : diwan.DispatchDate,
                        (diwan.ReplyDate ?? diwan.UpdatedAt ?? diwan.CreatedAt).Date),
                    StudyLinkedDocument.StartOrder => (order.OrderDate, (order.UpdatedAt ?? order.CreatedAt).Date),
                    _ => null
                };
                if (dates is not { } range) continue;
                var (start, end) = (range.Start.Date, range.End.Date);
                project.Stages.Add(new ProjectStage
                {
                    Name = StudyRules.Name(document),
                    LinkedDocument = document,
                    SortOrder = ++sortOrder,
                    Weight = 0,   // لا تدخل في نسبة الإنجاز (StudyRules.ProjectProgress)
                    Status = StudyStageStatus.Closed,
                    PlannedStartDate = start,
                    ActualStartDate = start,
                    PlannedEndDate = end < start ? start : end,
                    ActualEndDate = end < start ? start : end,
                    ClosedByUserId = viewer.Id,
                    ClosedAt = now
                });
            }

            project.Departments.Add(new ProjectDepartment
            {
                DepartmentId = order.CompetentDepartmentId,
                AddedByUserId = viewer.Id,
                AddedAt = now
            });

            await _service.AddAsync(project);
            await _kit.LogAsync(studyRequest.Id, StudyEntityType.Project, project.Id, StudyLogAction.Created,
                automatic
                    ? $"أُنشئ المشروع {project.Code} — {project.Name} تلقائياً باعتماد أمر البدء {order.OrderNumber}"
                    : $"أنشأ المشروع {project.Code} — {project.Name}",
                $"المراحل: {project.Stages.Count}");
            await _kit.NotifyDepartmentAddedAsync(project, order.CompetentDepartmentId);
            await _kit.NotifyProjectFollowersAsync(project, "أُنشئ مشروع دراسات",
                $"بدأ المشروع من أمر البدء {order.OrderNumber} — القسم المختص: {order.CompetentDepartment?.Name}");
            return project;
        }
    }
}
