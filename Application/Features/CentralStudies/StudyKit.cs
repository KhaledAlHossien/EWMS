using Application.Common;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Archives;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using AutoMapper;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Identity;
using Domain.Entities.Notifications;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.Notifications;

namespace Application.Features.CentralStudies
{
    /// <summary>
    /// أدوات مشتركة لمعالجات فرع الدراسات (خدمة لكل طلب HTTP): المستخدم الحالي وصلاحياته، سجل الدراسة،
    /// سطور التواقيع مع «يستطيع التوقيع الآن»، إشعارات الموقّعين والمنشئ، وحلّ صاحب المرفق.
    /// </summary>
    public sealed class StudyKit
    {
        private readonly IUserService _users;
        private readonly IUserPermissionService _permissions;
        private readonly IStudyActivityLogService _log;
        private readonly IStudyApprovalService _approvals;
        private readonly INotificationService _notifications;
        private readonly IStudyRequestService _requests;
        private readonly IStudyAssignmentService _assignments;
        private readonly IStudyResponseService _responses;
        private readonly IStudyStartOrderService _startOrders;
        private readonly IStudyDiwanTransactionService _diwan;
        private readonly IStudyProjectService _projects;
        private readonly IStudyDrawingService _drawings;
        private Viewer? _viewer;
        private readonly Dictionary<int, (HashSet<int> Coordination, HashSet<int> Quality)> _planDepartmentsByBranch = [];
        private readonly Dictionary<int, StudyTrack> _projectTracks = [];

        public IMapper Mapper { get; }

        public StudyKit(
            IUserService users, IUserPermissionService permissions, IStudyActivityLogService log, IStudyApprovalService approvals,
            INotificationService notifications, IStudyRequestService requests, IStudyAssignmentService assignments,
            IStudyResponseService responses, IStudyStartOrderService startOrders, IStudyDiwanTransactionService diwan,
            IStudyProjectService projects, IStudyDrawingService drawings, IMapper mapper)
        {
            _users = users;
            _permissions = permissions;
            _log = log;
            _approvals = approvals;
            _notifications = notifications;
            _requests = requests;
            _assignments = assignments;
            _responses = responses;
            _startOrders = startOrders;
            _diwan = diwan;
            _projects = projects;
            _drawings = drawings;
            Mapper = mapper;
        }

        public async Task<Viewer> ViewerAsync() => _viewer ??= await Viewer.CurrentAsync(_users, _permissions);

        public Task<StudyChainDto> ChainAsync(int requestId) => _requests.GetChainAsync(requestId);

        // ════════════════════ سجل الدراسة ════════════════════

        public async Task LogAsync(int requestId, StudyEntityType type, int entityId, StudyLogAction action, string title, string? details = null)
        {
            var viewer = await ViewerAsync();
            await _log.AddAsync(CreateActivity(viewer, requestId, type, entityId, action, title, details));
        }

        public static StudyActivityLog CreateActivity(Viewer viewer, int requestId, StudyEntityType type, int entityId,
            StudyLogAction action, string title, string? details = null) =>
            new()
            {
                RequestId = requestId,
                UserId = viewer.Id,
                EntityType = type,
                EntityId = entityId,
                Action = action,
                Title = title.Length > 200 ? title[..200] : title,
                Details = string.IsNullOrWhiteSpace(details) ? null : details,
                CreatedAt = DateTime.Now
            };

        // ════════════════════ التواقيع ════════════════════

        /// <summary>هل يستطيع المستخدم التوقيع على هذا السطر الآن (صلاحية الصفة وحدّها، الترتيب، لا توقيعين لشخص واحد)</summary>
        public static bool CanDecide(Viewer viewer, StudyApproval row, IReadOnlyCollection<StudyApproval> siblings, ApprovalOwner owner)
        {
            if (!owner.Pending || row.Decision != StudyDecision.Pending) return false;
            if (!viewer.Has(StudyRules.SignPermission(row.SignerRole))) return false;
            if (!StudyRules.InScope(viewer, owner.BranchId)) return false;
            if (StudyRules.IsDepartmentRole(row.SignerRole) && !StudyRules.InDepartment(viewer, owner.RoleDepartmentId)) return false;
            if (siblings.Any(s => s.SortOrder < row.SortOrder && !StudyRules.IsPositive(s.Decision))) return false;
            if (!viewer.IsSuperAdmin && siblings.Any(s => s.Id != row.Id && s.SignerUserId == viewer.Id)) return false;
            return true;
        }

        public async Task<List<StudyApprovalDto>> ApprovalsAsync(ApprovalOwner owner)
        {
            var viewer = await ViewerAsync();
            var rows = await _approvals.GetForOwnerAsync(owner.Type, owner.Id);
            return rows.Select(row =>
            {
                var dto = Mapper.Map<StudyApprovalDto>(row);
                dto.CanDecide = CanDecide(viewer, row, rows, owner);
                return dto;
            }).ToList();
        }

        /// <summary>
        /// يستبدل سطور التوقيع بسطور جديدة معلّقة (يحفظها حفظ المستند التالي — السياق نفسه).
        /// track: لتسليم المشروع فقط (المركزية أو الفرع الجغرافي).
        /// </summary>
        public Task ResetApprovalsAsync(StudyEntityType type, int ownerId, StudyTrack track = StudyTrack.Full) =>
            _approvals.ReplaceForOwnerAsync(type, ownerId, StudyRules.BuildApprovalRows(type, ownerId, track));

        // ════════════════════ الإشعارات ════════════════════

        private static string RelatedType(StudyEntityType type) => "Study" + type;

        /// <summary>صفحة تسليم المشروع في الواجهة (/studies/projects/:id/handover): توقيعه وإشعار من يوقّعه</summary>
        public const string HandoverNotice = "StudyProjectHandover";
        /// <summary>صفحة الطباعة والأرشفة في الواجهة (/studies/projects/:id/archive)</summary>
        public const string ArchiveNotice = "StudyProjectArchive";

        // ─────────── متابعة المشروع: إدارة المشاريع تُعلَم بكل محطة (2026-12-15) ───────────

        /// <summary>
        /// من وصله في هذا الطلب إشعار عن مشروع (صفحة المشروع أو تسليمه أو أرشفته)، ليُستثنى من إشعار المتابعة فلا يصله الحدث مرتين.
        /// StudyKit مسجّل scoped، فالقائمة تخص الطلب الحالي وحده.
        /// </summary>
        private readonly Dictionary<int, HashSet<int>> _projectRecipients = [];

        private static bool IsProjectNotice(string? type) =>
            type == RelatedType(StudyEntityType.Project) || type == HandoverNotice || type == ArchiveNotice;

        /// <summary>كل إشعار يرسله StudyKit يمرّ من هنا، فيُعرف من أُعلم بالمشروع قبل إشعار المتابعة</summary>
        private async Task AddNotesAsync(List<Notification> notes)
        {
            await _notifications.AddRangeAsync(notes);
            foreach (var n in notes.Where(n => n.RelatedEntityId != null && IsProjectNotice(n.RelatedEntityType)))
            {
                var projectId = n.RelatedEntityId!.Value;
                if (!_projectRecipients.TryGetValue(projectId, out var set)) _projectRecipients[projectId] = set = [];
                set.Add(n.UserId);
            }
        }

        /// <summary>
        /// محطة في مشروع: لحاملي FollowStudyProjects في فرعه (إدارة المشاريع، المساران)، بلا من نفّذها ولا من أُعلم بها في هذا الطلب.
        /// يُستدعى بعد إشعارات الخطوة نفسها (آخر الـ handler).
        /// </summary>
        public Task NotifyProjectFollowersAsync(StudyProject project, string title, string message, string? relatedEntityType = null) =>
            NotifyProjectFollowersAsync(project.Id, project.BranchId, $"{project.Code} — {project.Name}", title, message, relatedEntityType);

        public async Task NotifyProjectFollowersAsync(int projectId, int branchId, string projectLabel, string title, string message,
            string? relatedEntityType = null)
        {
            var already = _projectRecipients.TryGetValue(projectId, out var set) ? set : [];
            var now = DateTime.Now;
            var notes = (await ProjectFollowersAsync(branchId)).Where(id => !already.Contains(id)).Select(id => new Notification
            {
                UserId = id,
                Title = title,
                Message = $"{projectLabel}: {message}",
                Type = NotificationType.StudyProjectProgress,
                RelatedEntityType = relatedEntityType ?? RelatedType(StudyEntityType.Project),
                RelatedEntityId = projectId,
                CreatedAt = now
            }).ToList();
            if (notes.Count > 0) await AddNotesAsync(notes);
        }

        /// <summary>
        /// رئيس الفرع (حاملو SignStudyAsBranchHead في فرع المشروع) — عند تسليم المشروع، واقتراب نهايته، وبلوغ إنجازه 80%
        /// (طلب الواجهة 2026-12-20). بلا من نفّذ الإجراء ولا من أُعلم بالمشروع في هذا الطلب.
        /// </summary>
        public async Task NotifyBranchHeadsAsync(StudyProject project, string title, string message, IEnumerable<int>? extraRecipients = null)
        {
            var viewer = await ViewerAsync();
            var already = _projectRecipients.TryGetValue(project.Id, out var set) ? set : [];
            var heads = await _permissions.GetUsersWithPermissionAsync(StudyPermissions.SignAsBranchHead, branchId: project.BranchId);
            var now = DateTime.Now;
            var notes = heads.Select(u => u.Id).Concat(extraRecipients ?? [])
                .Where(id => id != viewer.Id && !already.Contains(id)).Distinct()
                .Select(id => new Notification
                {
                    UserId = id,
                    Title = title,
                    Message = $"{project.Code} — {project.Name}: {message}",
                    Type = NotificationType.StudyProjectProgress,
                    RelatedEntityType = RelatedType(StudyEntityType.Project),
                    RelatedEntityId = project.Id,
                    CreatedAt = now
                }).ToList();
            if (notes.Count > 0) await AddNotesAsync(notes);
        }

        /// <summary>متابعو مشاريع الفرع (حاملو FollowStudyProjects)، بلا من نفّذ الإجراء</summary>
        public async Task<List<int>> ProjectFollowersAsync(int branchId)
        {
            var viewer = await ViewerAsync();
            return (await FollowerIdsAsync(branchId)).Where(id => id != viewer.Id).ToList();
        }

        private async Task<List<int>> FollowerIdsAsync(int branchId) =>
            (await _permissions.GetUsersWithPermissionAsync(StudyPermissions.FollowProjects, branchId: branchId)).Select(u => u.Id).Distinct().ToList();

        // ─────────── من يوقّع الآن ومن يصدر التالي: مصدر واحد للإشعار وللعرض في المستند ───────────

        /// <summary>أول صفة لم توقّع بعد ومن يملك صلاحيتها ضمن حدّها (الفرع أو القسم المعني)، بلا من وقّع هذا المستند</summary>
        private async Task<(StudyApproval? Row, List<User> Holders)> NextSignerHoldersAsync(ApprovalOwner owner)
        {
            var rows = await _approvals.GetForOwnerAsync(owner.Type, owner.Id);
            var next = rows.Where(r => r.Decision == StudyDecision.Pending).OrderBy(r => r.SortOrder).FirstOrDefault();
            if (next == null || rows.Any(r => r.SortOrder < next.SortOrder && !StudyRules.IsPositive(r.Decision)))
                return (null, []);

            var permission = StudyRules.SignPermission(next.SignerRole);
            var holders = StudyRules.IsDepartmentRole(next.SignerRole)
                ? (owner.RoleDepartmentId is int dept ? await _permissions.GetUsersWithPermissionAsync(permission, departmentId: dept) : [])
                : await _permissions.GetUsersWithPermissionAsync(permission, branchId: owner.BranchId);
            var signed = rows.Where(r => r.SignerUserId != null).Select(r => r.SignerUserId!.Value).ToHashSet();
            return (next, holders.Where(u => !signed.Contains(u.Id)).ToList());
        }

        /// <summary>لحاملي صلاحية أول صفة لم توقّع بعد، ضمن حدّها (الفرع أو القسم المعني)</summary>
        public async Task NotifyNextSignersAsync(ApprovalOwner owner)
        {
            var (next, recipients) = await NextSignerHoldersAsync(owner);
            if (next == null) return;

            var now = DateTime.Now;
            var handover = owner.Type == StudyEntityType.Project;
            var schedule = owner.Type == StudyEntityType.ExecutionSchedule;
            var quality = owner.Type == StudyEntityType.QualityApproval;
            var notes = recipients.Select(u => new Notification
            {
                UserId = u.Id,
                Title = handover ? "تسليم مشروع بانتظار توقيعك" : schedule ? "جدول زمني لتنفيذ مشروع بانتظار توقيعك"
                    : quality ? "اعتماد ضبط جودة بانتظار توقيعك" : "مستند دراسات بانتظار توقيعك",
                Message = (handover ? $"تسليم المشروع {owner.Number}"
                              : schedule ? $"الجدول الزمني لتنفيذ المشروع {owner.Number}"
                              : quality ? $"اعتماد ضبط الجودة للمشروع {owner.Number}"
                              : $"{StudyRules.Name(owner.Type)} {owner.Number}")
                          + $" — بصفة {StudyRules.Name(next.SignerRole)}",
                Type = NotificationType.StudyApprovalRequested,
                // المخطط واعتماد الجودة يُراجَعان في صفحة المشروع
                RelatedEntityType = handover ? HandoverNotice : schedule || quality ? RelatedType(StudyEntityType.Project) : RelatedType(owner.Type),
                RelatedEntityId = owner.Id,
                CreatedAt = now
            }).ToList();
            if (notes.Count > 0) await AddNotesAsync(notes);
        }

        /// <summary>
        /// أُضيف قسم مشاركاً في مشروع (عند إنشائه = القسم المختص، أو بالإضافة لاحقاً): لرئيس القسم = من يملك صلاحية إضافة
        /// أعضاء المشروع في ذلك القسم (هو من يعيّن فريقه)، بلا من أضافه (قرار المستخدم 2026-12-09).
        /// </summary>
        public async Task NotifyDepartmentAddedAsync(StudyProject project, int departmentId)
        {
            var viewer = await ViewerAsync();
            var heads = await DepartmentHoldersAsync(StudyPermissions.AddProjectMember, departmentId);
            var now = DateTime.Now;
            var notes = heads.Select(u => u.Id).Where(id => id != viewer.Id).Distinct().Select(id => new Notification
            {
                UserId = id,
                Title = "قسمك مشارك في مشروع دراسات",
                Message = $"{project.Code} — {project.Name}: عيّن أعضاء قسمك في فريق المشروع",
                Type = NotificationType.StudyProjectDepartmentAdded,
                RelatedEntityType = RelatedType(StudyEntityType.Project),
                RelatedEntityId = project.Id,
                CreatedAt = now
            }).ToList();
            if (notes.Count > 0) await AddNotesAsync(notes);
        }

        /// <summary>
        /// أُسندت مرحلة إلى قسم (عند إضافتها، أو بتغيير القسم المسؤول): لمن يملك صلاحية إضافة مهام المراحل في ذلك القسم
        /// (رئيسه، وهو من يقسّم المرحلة مهاماً)، بلا من أسندها (قرار المستخدم 2026-12-09).
        /// </summary>
        public async Task NotifyStageAssignedAsync(StudyProject project, ProjectStage stage, int departmentId)
        {
            var viewer = await ViewerAsync();
            var heads = await DepartmentHoldersAsync("CreateStudyTask", departmentId);
            var now = DateTime.Now;
            var notes = heads.Select(u => u.Id).Where(id => id != viewer.Id).Distinct().Select(id => new Notification
            {
                UserId = id,
                Title = stage.IsQualityControl ? "مرحلة ضبط جودة جديدة لقسمك" : "مرحلة جديدة لقسمك في مشروع دراسات",
                Message = $"«{stage.Name}» في المشروع {project.Code} — {project.Name}: قسّمها مهاماً",
                Type = NotificationType.StudyStageAssigned,
                RelatedEntityType = RelatedType(StudyEntityType.Project),
                RelatedEntityId = project.Id,
                CreatedAt = now
            }).ToList();
            if (notes.Count > 0) await AddNotesAsync(notes);
        }

        public async Task<IReadOnlyCollection<Notification>> ProjectReactivationNotificationsAsync(StudyProject project, int requestId, CancellationToken ct)
        {
            var (assignees, departments) = await _projects.GetOpenTaskRecipientsAsync(project.Id, ct);
            var recipients = assignees.ToHashSet();
            if (project.ManagerUserId is int manager) recipients.Add(manager);
            if (departments.Count > 0)
            {
                var departmentIds = departments.ToHashSet();
                var heads = await _permissions.GetUsersWithPermissionAsync(StudyPermissions.AddProjectMember, branchId: project.BranchId);
                recipients.UnionWith(heads.Where(u => u.DepartmentId is int id && departmentIds.Contains(id)).Select(u => u.Id));
            }

            var owner = ApprovalOwner.Of(project, requestId) with { Pending = true };
            var (_, holders) = await NextSignerHoldersAsync(owner);
            var signers = holders.Select(u => u.Id).ToHashSet();
            recipients.UnionWith(signers);
            recipients.UnionWith(await FollowerIdsAsync(project.BranchId));   // إدارة المشاريع تتابع المشروع (المستلمون هنا لا يُستثنى منهم المنفّذ)

            var now = DateTime.Now;
            var projectLabel = $"{project.Code} — {project.Name}";
            return recipients.Select(id =>
            {
                var needsSignature = signers.Contains(id);
                return new Notification
                {
                    UserId = id,
                    Title = "أُعيد تفعيل مشروع دراسات",
                    Message = needsSignature ? $"{projectLabel} — عاد تسليم المشروع إلى قائمة انتظار توقيعك" : projectLabel,
                    Type = NotificationType.StudyProjectReactivated,
                    RelatedEntityType = needsSignature ? HandoverNotice : RelatedType(StudyEntityType.Project),
                    RelatedEntityId = project.Id,
                    CreatedAt = now
                };
            }).ToList();
        }

        /// <summary>المستند التالي بعد مستند معتمد: صلاحية من يصدره وحدّه، وبيانات الطلب لنص الإشعار</summary>
        /// <param name="ExcludeCoordination">التكليف وأمر البدء والمشروع لدراسة المركزية: لا يُعدّ قسم التنسيق والارتباط من مصدريها (StudyRules.CanIssueCentralDocument)</param>
        private sealed record NextStepTarget(string Permission, string NextName, int BranchId, int? DepartmentId, StudyRequest Request, string Number,
            string? NotificationTitle = null, bool ExcludeCoordination = false);

        /// <summary>
        /// المستند التالي بعد مستند معتمد. دراسة الفرع الجغرافي تسير بالسلسلة نفسها: التكليف تصدره إدارة المشاريع (حاملو صلاحيته
        /// في الفرع) كالمركزية، أما أمر البدء والمشروع فيصدرهما موظفو التنسيق والارتباط (قسم التكليف المتابع).
        /// </summary>
        private async Task<NextStepTarget?> NextStepOfAsync(StudyEntityType approvedType, int docId)
        {
            switch (approvedType)
            {
                case StudyEntityType.Request:
                    var request = await _requests.GetByIdAsync(docId) ?? throw new KeyNotFoundException("الطلب غير موجود");
                    var regional = StudyRules.IsRegional(request);
                    return new("CreateStudyAssignment",
                        regional ? $"التكليف الداخلي لفرع {request.StudyBranch.Name}" : "التكليف الداخلي",
                        request.BranchId, null, request, request.RequestNumber, ExcludeCoordination: !regional);
                case StudyEntityType.Assignment:
                    var assignment = await _assignments.GetByIdAsync(docId) ?? throw new KeyNotFoundException("التكليف غير موجود");
                    return new("CreateStudyResponse", "إشعار الرد", assignment.Request.BranchId, assignment.FollowingDepartmentId,
                        assignment.Request, assignment.AssignmentNumber);
                case StudyEntityType.Response:
                    // الرد ← معاملة الديوان: تُنشأ، أو بعد رفض مركزي واعتماد الرد المعدّل تُحدَّث المعاملة نفسها وتُرسل من جديد
                    var response = await _responses.GetByIdAsync(docId) ?? throw new KeyNotFoundException("الرد غير موجود");
                    if (response.StartOrder != null) return null;
                    var branchId = response.Assignment.Request.BranchId;
                    return response.DiwanTransaction switch
                    {
                        null => new(StudyPermissions.CreateDiwan, "معاملة الديوان", branchId, null, response.Assignment.Request, response.ResponseNumber),
                        { Stage: StudyDiwanStage.ReadyToResend } => new(StudyPermissions.EditDiwan, "صادر جديد في معاملة الديوان", branchId, null,
                            response.Assignment.Request, response.ResponseNumber, "إشعار رد معدّل بانتظار صادر جديد في معاملة الديوان"),
                        _ => null
                    };
                case StudyEntityType.DiwanTransaction:
                    // المعاملة ← أمر البدء، بإحالة رئيس الفرع بموافقة مركزية وتوصية ليست «غير متاح» (وإلا أُغلقت السلسلة)
                    var diwan = await _diwan.GetByIdAsync(docId) ?? throw new KeyNotFoundException("معاملة الديوان غير موجودة");
                    if (diwan.Stage != StudyDiwanStage.CentralApproved || diwan.CentralDecision != StudyDiwanDecision.Approved
                        || diwan.Response.Recommendation == StudyRecommendation.NotAvailable || diwan.Response.StartOrder != null)
                        return null;
                    return new("CreateStudyStartOrder", "أمر البدء", diwan.Response.Assignment.Request.BranchId,
                        RegionalFollowerDepartment(diwan.Response.Assignment), diwan.Response.Assignment.Request, diwan.TransactionNumber,
                        ExcludeCoordination: !StudyRules.IsRegional(diwan.Response.Assignment.Request));
                case StudyEntityType.StartOrder:
                    var order = await _startOrders.GetByIdAsync(docId) ?? throw new KeyNotFoundException("أمر البدء غير موجود");
                    return new("CreateStudyProject", "مشروع الدراسة", order.Response.Assignment.Request.BranchId,
                        RegionalFollowerDepartment(order.Response.Assignment), order.Response.Assignment.Request, order.OrderNumber,
                        ExcludeCoordination: !StudyRules.IsRegional(order.Response.Assignment.Request));
                default:
                    return null;
            }
        }

        /// <summary>قسم التكليف المتابع (التنسيق والارتباط) لدراسة فرع جغرافي، وإلا لا قسم (الفرع كله كالمركزية)</summary>
        private static int? RegionalFollowerDepartment(StudyAssignment assignment) =>
            StudyRules.IsRegional(assignment.Request) ? assignment.FollowingDepartmentId : null;

        private async Task<List<User>> IssuersOfAsync(NextStepTarget t)
        {
            var holders = t.DepartmentId is int dept
                ? await _permissions.GetUsersWithPermissionAsync(t.Permission, departmentId: dept)
                : await _permissions.GetUsersWithPermissionAsync(t.Permission, branchId: t.BranchId);
            if (!t.ExcludeCoordination) return holders;
            var (coordination, _) = await PlanDepartmentsAsync(t.BranchId);
            return holders.Where(u => OrganizationRole.IsSystemAdmin(u)
                                      || !(u.DepartmentId is int d && coordination.Contains(d))).ToList();
        }

        /// <summary>حاملو صلاحية في قسم واحد (مثل موظفي القسم المتابع الذين يعدّلون الرد)</summary>
        public Task<List<User>> DepartmentHoldersAsync(string permission, int departmentId) =>
            _permissions.GetUsersWithPermissionAsync(permission, departmentId: departmentId);

        /// <summary>
        /// رؤساء قسم التنسيق والارتباط في فرع الدراسة (قرار المستخدم 2026-11-28: مدير مشروع الفرع الجغرافي رئيس هذا القسم):
        /// النشطون الذين يملكون صلاحية التوقيع بصفة التنسيق والارتباط ولهم قسم، بلا مدير النظام. لا يُستنتج المنصب من اسم الدور.
        /// </summary>
        public async Task<List<User>> CoordinationHeadsAsync(int branchId) =>
            (await _permissions.GetUsersWithPermissionAsync(StudyRules.SignPermission(StudySignerRole.Coordination), branchId: branchId))
                .Where(u => u.DepartmentId != null && !OrganizationRole.IsSystemAdmin(u))
                .GroupBy(u => u.Id).Select(g => g.First()).OrderBy(u => u.FullName).ToList();

        /// <summary>أقسام التنسيق والارتباط في فرع الدراسة = أقسام رؤسائه (المتابع لدراسات الأفرع الجغرافية)</summary>
        public async Task<HashSet<int>> CoordinationDepartmentsAsync(int branchId) =>
            (await CoordinationHeadsAsync(branchId)).Select(u => u.DepartmentId!.Value).ToHashSet();

        /// <summary>رؤساء ضبط الجودة: من يملك التوقيع بصفته في فرع الدراسة وله قسم (لا باسم الدور)؛ قسمهم قسم ضبط الجودة</summary>
        public async Task<List<User>> QualityHeadsAsync(int branchId) =>
            (await _permissions.GetUsersWithPermissionAsync(StudyPermissions.SignAsQualityControl, branchId: branchId))
                .Where(u => u.DepartmentId != null && !OrganizationRole.IsSystemAdmin(u))
                .GroupBy(u => u.Id).Select(g => g.First()).OrderBy(u => u.FullName).ToList();

        /// <summary>أقسام ضبط الجودة في فرع الدراسة = أقسام رؤسائه</summary>
        public async Task<HashSet<int>> QualityDepartmentsAsync(int branchId) =>
            (await QualityHeadsAsync(branchId)).Select(u => u.DepartmentId!.Value).ToHashSet();

        /// <summary>أقسام التنسيق وضبط الجودة مرة واحدة لكل فرع في الطلب (أعلام القوائم تسأل عنها لكل مشروع ومهمة)</summary>
        private async Task<(HashSet<int> Coordination, HashSet<int> Quality)> PlanDepartmentsAsync(int branchId)
        {
            if (!_planDepartmentsByBranch.TryGetValue(branchId, out var departments))
                _planDepartmentsByBranch[branchId] = departments =
                    (await CoordinationDepartmentsAsync(branchId), await QualityDepartmentsAsync(branchId));
            return departments;
        }

        /// <summary>يصدر هذا المستخدم التكليف أو أمر البدء لهذه الدراسة (StudyRules.CanIssueCentralDocument) — دون الصلاحية وحدّ الفرع</summary>
        public async Task<bool> CanIssueCentralDocumentAsync(Viewer viewer, StudyRequest request)
        {
            var track = StudyRules.TrackOf(request);
            if (viewer.IsSuperAdmin || track == StudyTrack.Coordination) return true;
            var (coordination, _) = await PlanDepartmentsAsync(request.BranchId);
            return StudyRules.CanIssueCentralDocument(viewer, track, coordination);
        }

        /// <param name="message">StudyRules.CentralAssignmentNotCoordination أو CentralStartOrderNotCoordination</param>
        public async Task EnsureCanIssueCentralDocumentAsync(Viewer viewer, StudyRequest request, string message)
        {
            if (!await CanIssueCentralDocumentAsync(viewer, request)) throw new UnauthorizedAccessException(message);
        }

        /// <summary>من يدير مراحل العمل ومراحل الجودة في مشروع بهذا الفرع والمسار (StudyRules.PlanAccessOf) — دون الصلاحية وحدّ الفرع والخطوة</summary>
        public async Task<StudyRules.PlanAccess> PlanAccessAsync(Viewer viewer, int branchId, StudyTrack track)
        {
            if (viewer.IsSuperAdmin) return new(true, true);
            var (coordination, quality) = await PlanDepartmentsAsync(branchId);
            return StudyRules.PlanAccessOf(viewer, track, coordination, quality);
        }

        /// <summary>مسار المشروع: من طلبه إن حُمِّل، وإلا باستعلام واحد لكل مشروع في الطلب</summary>
        public async Task<StudyTrack> TrackOfAsync(StudyProject project)
        {
            if (project.Request?.StudyBranch is { } studyBranch) return studyBranch.Track;
            if (!_projectTracks.TryGetValue(project.Id, out var track))
                _projectTracks[project.Id] = track = await _projects.GetTrackAsync(project.Id);
            return track;
        }

        public async Task<StudyRules.PlanAccess> PlanAccessAsync(Viewer viewer, StudyProject project) =>
            viewer.IsSuperAdmin ? new(true, true) : await PlanAccessAsync(viewer, project.BranchId, await TrackOfAsync(project));

        /// <summary>
        /// إدارة مرحلة من هذا النوع (ومهامها) في المشروع الآن: 400 إن لم تسمح خطوة المشروع، و403 لمن لا يديرها
        /// (مراحل العمل بقاعدة المسار، ومراحل الجودة لقسم ضبط الجودة وحده)
        /// </summary>
        public async Task EnsureCanManageStageAsync(Viewer viewer, StudyProject project, bool qualityStage)
        {
            if (StudyRules.AwaitingBranchHeadQuality(project))
                throw new InvalidOperationException(StudyRules.AwaitingBranchHeadQualityMessage);
            StudyRules.EnsurePhaseAllows(project.QualityPhase, qualityStage);
            var access = await PlanAccessAsync(viewer, project);
            if (!(qualityStage ? access.Quality : access.Work))
                throw new UnauthorizedAccessException(StudyRules.PlanManagerOnly(await TrackOfAsync(project), qualityStage));
        }

        /// <summary>
        /// انتقال في معاملة الديوان: لحاملي صلاحية صاحب الخطوة التالية ضمن حدّها (القسم إن حُدد، وإلا فرع الدراسة)،
        /// ومعهم مستلمون إضافيون (منشئ المعاملة أو الرد)، بلا من نفّذ الانتقال الآن.
        /// </summary>
        /// <param name="relatedEntityType">صفحة غير صفحة المستند نفسه (ArchiveNotice)؛ بلا قيمة = "Study" + relatedType</param>
        public async Task NotifyHoldersAsync(string permission, int branchId, int? departmentId, string title, string message,
            StudyEntityType relatedType, int relatedId, IEnumerable<int>? extraRecipients = null, string? relatedEntityType = null)
        {
            var viewer = await ViewerAsync();
            var holders = departmentId is int dept
                ? await DepartmentHoldersAsync(permission, dept)
                : await _permissions.GetUsersWithPermissionAsync(permission, branchId: branchId);
            var recipients = holders.Select(u => u.Id).Concat(extraRecipients ?? []).Where(id => id != viewer.Id).Distinct();
            var now = DateTime.Now;
            var notes = recipients.Select(id => new Notification
            {
                UserId = id,
                Title = title,
                Message = message,
                Type = NotificationType.StudyNextStepReady,
                RelatedEntityType = relatedEntityType ?? RelatedType(relatedType),
                RelatedEntityId = relatedId,
                CreatedAt = now
            }).ToList();
            if (notes.Count > 0) await AddNotesAsync(notes);
        }

        /// <summary>
        /// «من عليه الخطوة» في معاملة الديوان بحسب مرحلتها: رئيس الفرع (nextSigners)، أو في nextIssuers: مصدر أمر البدء، مستلم الرفض
        /// المركزي، موقّع التخطيط أثناء التعديل التخطيطي، القسم المتابع (أو موقّعو الرد بعد إرساله) أثناء التعديل الفني، وموظف الديوان.
        /// </summary>
        public async Task AddDiwanWhoIsNextAsync(StudyDiwanTransactionDto dto, StudyDiwanTransaction t)
        {
            var branchId = t.Response.Assignment.Request.BranchId;
            List<User>? holders = null;
            switch (t.Stage)
            {
                case StudyDiwanStage.AtBranchHead:
                case StudyDiwanStage.CentralApproved:
                    await AddWhoIsNextAsync(dto, StudyEntityType.DiwanTransaction, t.Id, ApprovalOwner.Of(t));
                    return;
                case StudyDiwanStage.CentralRejected:
                    holders = await _permissions.GetUsersWithPermissionAsync(StudyPermissions.HandleDiwanRejection, branchId: branchId);
                    break;
                case StudyDiwanStage.PlanningRevision:
                case StudyDiwanStage.TechnicalRevision when t.Response.Status == StudyDocumentStatus.PendingApproval:
                    (_, holders) = await NextSignerHoldersAsync(ApprovalOwner.Of(t.Response));
                    break;
                case StudyDiwanStage.TechnicalRevision:
                    holders = await DepartmentHoldersAsync(StudyPermissions.EditResponse, t.Response.Assignment.FollowingDepartmentId);
                    break;
                case StudyDiwanStage.ReturnedToDiwan:
                case StudyDiwanStage.ReadyToResend:
                    holders = await _permissions.GetUsersWithPermissionAsync(StudyPermissions.EditDiwan, branchId: branchId);
                    break;
            }
            if (holders != null) (dto.NextIssuers, dto.NextIssuersTotal) = ShownPeople(holders);
        }

        /// <summary>
        /// اعتُمد مستند: لأصحاب صلاحية إصدار المستند التالي، لأنه يُصدَر ولا يُوقَّع فلا يصل إليهم إشعار التواقيع.
        /// الطلب ← التكليف (حامل CreateStudyAssignment في الفرع)، التكليف ← الرد (حامل CreateStudyResponse في القسم المتابع)،
        /// الرد ← معاملة الديوان (CreateStudyDiwanTransaction في الفرع، أو EditStudyDiwanTransaction بعد رفض مركزي)،
        /// المعاملة ← أمر البدء (CreateStudyStartOrder، بقرار موافقة)، أمر البدء ← المشروع (CreateStudyProject في الفرع).
        /// يُستثنى من اعتمد أو سجّل الآن، ولا يُستثنى المدير العام (قرار المستخدم 2026-11-09). غير ذلك (CDA، المشروع) لا شيء.
        /// </summary>
        public async Task NotifyNextStepAsync(StudyEntityType approvedType, int docId)
        {
            var target = await NextStepOfAsync(approvedType, docId);
            if (target == null) return;

            var viewer = await ViewerAsync();
            var recipients = (await IssuersOfAsync(target)).Where(u => u.Id != viewer.Id).Select(u => u.Id);
            var notes = NextStepNotes(target, approvedType, docId, recipients);
            if (notes.Count > 0) await AddNotesAsync(notes);
        }

        private static List<Notification> NextStepNotes(NextStepTarget target, StudyEntityType approvedType, int docId, IEnumerable<int> recipients)
        {
            var now = DateTime.Now;
            var message = $"{StudyRules.Name(approvedType)} {target.Number} — {target.Request.MainBeneficiary}"
                          + (target.Request.Urgency == StudyUrgency.Urgent ? " (مستعجل)" : "");
            return recipients.Distinct().Select(id => new Notification
            {
                UserId = id,
                Title = target.NotificationTitle ?? $"دراسة بانتظار إصدار {target.NextName}",
                Message = message,
                Type = NotificationType.StudyNextStepReady,
                RelatedEntityType = RelatedType(approvedType),
                RelatedEntityId = docId,
                CreatedAt = now
            }).ToList();
        }

        /// <summary>
        /// استدراك إشعار «الخطوة التالية» (TaskReminderWorker، كل دورة): إشعار الاعتماد يُرسل مرة واحدة لحاملي صلاحية الإصدار
        /// لحظتها، فمن نال الصلاحية أو انتقل إلى القسم المعني بعدها لم يصله شيء (حالة 2026-12-09: مُنح رئيس القسم المتابع صلاحية
        /// كتابة الرد بعد اعتماد التكليف). لكل مستند معتمد لم يصدر تاليه: يُرسل لمن يصدره الآن ولم يصله إشعار عنه من قبل،
        /// بلا من وقّع المستند (تصرّف فيه) ولا منشئ الطلب. لا يحتاج مستخدماً حالياً. يُعيد عدد الإشعارات.
        /// </summary>
        public async Task<int> CatchUpNextStepAsync(DateTime now)
        {
            var sent = 0;
            // مهلة: إشعار الاعتماد نفسه يُكتب بعد حفظ المستند في الطلب ذاته
            foreach (var (type, id) in await _requests.GetAwaitingNextStepAsync(now.AddMinutes(-5)))
            {
                var target = await NextStepOfAsync(type, id);
                if (target == null) continue;
                var skip = await _notifications.GetRecipientsAsync(NotificationType.StudyNextStepReady, RelatedType(type), id);
                if (type == StudyEntityType.Request) skip.Add(target.Request.CreatedByUserId);
                else skip.UnionWith((await _approvals.GetForOwnerAsync(type, id))
                    .Where(r => r.SignerUserId != null).Select(r => r.SignerUserId!.Value));
                var recipients = (await IssuersOfAsync(target)).Select(u => u.Id).Where(u => !skip.Contains(u)).ToList();
                if (recipients.Count == 0) continue;
                var notes = NextStepNotes(target, type, id, recipients);
                await _notifications.AddRangeAsync(notes);
                sent += notes.Count;
            }
            return sent;
        }

        /// <summary>أقصى عدد أسماء يُعرض في «من يوقّع أو يصدر التالي» (الباقي يُذكر عدداً)</summary>
        private const int MaxShownPeople = 8;

        /// <summary>
        /// للعرض: الأسماء بلا المدير العام أبداً (قرار المستخدم 2026-11-09 — يبقى مستلماً للإشعارات لا في هذه القائمة)،
        /// مرتبة بالاسم ومقصوصة، مع العدد الكلي.
        /// </summary>
        private static (List<StudyPersonDto> Shown, int Total) ShownPeople(IEnumerable<User> holders)
        {
            var people = holders.Where(u => !OrganizationRole.IsSystemAdmin(u)).GroupBy(u => u.Id).Select(g => g.First())
                .OrderBy(u => u.FullName).ToList();
            var shown = people.Take(MaxShownPeople).Select(u => new StudyPersonDto
            {
                Id = u.Id,
                FullName = u.FullName,
                DepartmentId = u.DepartmentId,
                DepartmentName = u.Department?.Name,
                JobTitle = u.Role?.Name
            }).ToList();
            return (shown, people.Count);
        }

        /// <summary>المستند التالي لم يصدر بعد (أو أُلغي) بحسب سلسلة الدراسة</summary>
        private static bool NextMissing(StudyEntityType type, StudyChainDto? c)
        {
            if (c == null) return false;
            var cancelled = (int)StudyDocumentStatus.Cancelled;
            return type switch
            {
                // المساران بالتكليف بعد الطلب؛ مشروع فرع جغرافي قديم أُنشئ بالإحالة المباشرة (قبل 2026-11-29) بلا تكليف يُعدّ تالياً
                StudyEntityType.Request => (c.AssignmentId == null || c.AssignmentStatus == cancelled)
                                           && (c.ProjectId == null || c.ProjectStatus == (int)StudyProjectStatus.Cancelled),
                StudyEntityType.Assignment => c.ResponseId == null || c.ResponseStatus == cancelled,
                StudyEntityType.Response => c.DiwanId == null || c.DiwanStage == (int)StudyDiwanStage.ReadyToResend,
                StudyEntityType.DiwanTransaction => c.StartOrderId == null || c.StartOrderStatus == cancelled,
                StudyEntityType.StartOrder => c.ProjectId == null || c.ProjectStatus == (int)StudyProjectStatus.Cancelled,
                _ => false
            };
        }

        /// <summary>
        /// يملأ في تفاصيل المستند من يوقّعه الآن (بانتظار الاعتماد) أو من يصدر المستند التالي (معتمد ولم يصدر)،
        /// ليعرف المنشئ إلى من اتجه المستند ومن يتأخر عنده. owner = سطور التوقيع (لا طلب لها).
        /// </summary>
        public async Task AddWhoIsNextAsync(StudyDocumentDtoBase dto, StudyEntityType type, int docId, ApprovalOwner? owner = null)
        {
            if (dto.Status == (int)StudyDocumentStatus.PendingApproval && owner != null)
            {
                var (next, holders) = await NextSignerHoldersAsync(owner);
                if (next != null) (dto.NextSigners, dto.NextSignersTotal) = ShownPeople(holders);
            }
            else if (dto.Status == (int)StudyDocumentStatus.Approved && NextMissing(type, dto.Chain))
            {
                var target = await NextStepOfAsync(type, docId);
                if (target != null) (dto.NextIssuers, dto.NextIssuersTotal) = ShownPeople(await IssuersOfAsync(target));
            }
        }

        /// <summary>للمنشئ: اعتُمد مستنده نهائياً أو رُفض</summary>
        public async Task NotifyDecisionAsync(ApprovalOwner owner, bool approved, string? note)
        {
            var viewer = await ViewerAsync();
            if (owner.CreatedByUserId == viewer.Id) return;
            var handover = owner.Type == StudyEntityType.Project;
            await AddNotesAsync([new Notification
            {
                UserId = owner.CreatedByUserId,
                Title = handover ? (approved ? "سُلِّم مشروع دراسات" : "رُفض تسليم مشروع دراسات")
                    : approved ? "اعتُمد مستند دراسات" : "رُفض مستند دراسات",
                Message = $"{StudyRules.Name(owner.Type)} {owner.Number}"
                          + (approved ? handover ? " — اكتمل بتوقيع التسليم" : " — اعتُمد نهائياً" : $" — رفضه {viewer.User.FullName}: {note}"),
                Type = NotificationType.StudyDocumentDecided,
                RelatedEntityType = RelatedType(owner.Type),
                RelatedEntityId = owner.Id,
                CreatedAt = DateTime.Now
            }]);
        }

        /// <summary>مهمة مرحلة جديدة: للموظف المسند إليه، أو لمن يحدّث إنجاز المهام في المكتب/القسم</summary>
        public async Task NotifyTaskAssignedAsync(StageTask task, string projectCode)
        {
            var viewer = await ViewerAsync();
            List<int> recipients = task.TargetType switch
            {
                StudyTaskTarget.User => task.AssigneeUserId is int u ? [u] : [],
                StudyTaskTarget.Office => (await _permissions.GetUsersWithPermissionAsync(StudyPermissions.UpdateTaskProgress, officeId: task.OfficeId))
                    .Select(x => x.Id).ToList(),
                // مهمة القسم لكل موظفيه، بمكاتبهم وبلا مكتب (قرار المستخدم 2026-12-09)
                _ => (await _permissions.GetUsersWithPermissionAsync(StudyPermissions.UpdateTaskProgress, departmentId: task.DepartmentId))
                    .Select(x => x.Id).ToList()
            };
            var now = DateTime.Now;
            var notes = recipients.Where(id => id != viewer.Id).Distinct().Select(id => new Notification
            {
                UserId = id,
                Title = "مهمة جديدة في مشروع دراسات",
                Message = $"{projectCode} — {task.Title}",
                Type = NotificationType.StudyTaskAssigned,
                RelatedEntityType = "StudyTask",
                RelatedEntityId = task.Id,
                CreatedAt = now
            }).ToList();
            if (notes.Count > 0) await AddNotesAsync(notes);
        }

        // ════════════════════ صاحب المرفق ════════════════════

        /// <summary>
        /// حدود المرفق من صاحبه: العرض بصلاحية عرض المستند والتعديل بصلاحية تعديله (المخطط ونسخه لقسم المخطط)،
        /// ولا رفع ولا حذف على مستند ملغى.
        /// </summary>
        public async Task<AttachmentOwner> ResolveOwnerAsync(StudyEntityType type, int id)
        {
            const string missing = "صاحب المرفق غير موجود";
            switch (type)
            {
                case StudyEntityType.Request:
                    {
                        var r = await _requests.GetByIdAsync(id) ?? throw new KeyNotFoundException(missing);
                        return new(type, id, r.Id, r.BranchId, StudyPermissions.ViewRequests, StudyPermissions.EditRequest,
                            r.Status == StudyDocumentStatus.Cancelled, null);
                    }
                case StudyEntityType.Assignment:
                    {
                        var a = await _assignments.GetByIdAsync(id) ?? throw new KeyNotFoundException(missing);
                        return new(type, id, a.RequestId, a.Request.BranchId, StudyPermissions.ViewAssignments, StudyPermissions.EditAssignment,
                            a.Status == StudyDocumentStatus.Cancelled, null);
                    }
                case StudyEntityType.Response:
                    {
                        var r = await _responses.GetByIdAsync(id) ?? throw new KeyNotFoundException(missing);
                        return new(type, id, r.Assignment.RequestId, r.Assignment.Request.BranchId, StudyPermissions.ViewResponses, StudyPermissions.EditResponse,
                            r.Status == StudyDocumentStatus.Cancelled, null);
                    }
                case StudyEntityType.StartOrder:
                    {
                        var o = await _startOrders.GetByIdAsync(id) ?? throw new KeyNotFoundException(missing);
                        return new(type, id, o.Response.Assignment.RequestId, o.Response.Assignment.Request.BranchId,
                            StudyPermissions.ViewStartOrders, StudyPermissions.EditStartOrder, o.Status == StudyDocumentStatus.Cancelled, null);
                    }
                case StudyEntityType.DiwanTransaction:
                    {
                        var t = await _diwan.GetByIdAsync(id) ?? throw new KeyNotFoundException(missing);
                        // تُضاف المرفقات وتُحذف والمعاملة لدى الديوان فقط، وكتب الجولات السابقة لا تُحذف
                        var cancelled = t.Status == StudyDocumentStatus.Cancelled;
                        var locked = cancelled || !StudyRules.AtDiwan(t.Stage);
                        return new(type, id, t.Response.Assignment.RequestId, t.Response.Assignment.Request.BranchId,
                            StudyPermissions.ViewDiwan, StudyPermissions.EditDiwan, locked, null,
                            ClosedReason: locked && !cancelled ? $"مرفقات المعاملة تُضاف وتُحذف وهي لدى الديوان فقط (الآن: {StudyRules.Name(t.Stage)})" : null,
                            LockedBefore: StudyRules.LastRound(t)?.ReferredAt);
                    }
                case StudyEntityType.Project:
                    {
                        var p = await _projects.GetByIdAsync(id) ?? throw new KeyNotFoundException(missing);
                        return new(type, id, p.RequestId, p.BranchId, StudyPermissions.ViewProjects, StudyPermissions.EditProject,
                            p.Status == StudyProjectStatus.Cancelled, null, p.ManagerUserId, p.Id);
                    }
                case StudyEntityType.Drawing:
                    {
                        var d = await _drawings.GetDrawingAsync(id) ?? throw new KeyNotFoundException(missing);
                        var archived = StudyArchiveRules.DrawingsLocked(d.Project);
                        // المسار يُقرأ فقط لمخطط بانتظار المراجعة (حالة نادرة) — الجغرافي لا يُراجع
                        var keepLast = d.Status == DrawingStatus.PendingReview
                            && Drawings.StudyDrawingRules.KeepsLastFile(d.Kind, await _projects.GetTrackAsync(d.ProjectId) == StudyTrack.Coordination, d.Status);
                        return new(type, id, await _projects.GetRequestIdAsync(d.ProjectId), d.Project.BranchId,
                            StudyPermissions.ViewDrawings, StudyPermissions.EditDrawing, d.Project.Status == StudyProjectStatus.Cancelled || archived,
                            d.DepartmentId, null, d.ProjectId, archived ? StudyArchiveRules.DrawingsArchived : null,
                            AltViewPermission: StudyPermissions.ArchiveDrawings,
                            KeepLastFileReason: keepLast ? Drawings.StudyDrawingRules.LastFileInReview : null);
                    }
                case StudyEntityType.Version:
                    {
                        var v = await _drawings.GetVersionAsync(id) ?? throw new KeyNotFoundException(missing);
                        var archived = StudyArchiveRules.DrawingsLocked(v.Drawing.Project);
                        return new(type, id, await _projects.GetRequestIdAsync(v.Drawing.ProjectId), v.Drawing.Project.BranchId,
                            StudyPermissions.ViewDrawings, StudyPermissions.EditVersion, v.Drawing.Project.Status == StudyProjectStatus.Cancelled || archived,
                            v.Drawing.DepartmentId, null, v.Drawing.ProjectId, archived ? StudyArchiveRules.DrawingsArchived : null,
                            AltViewPermission: StudyPermissions.ArchiveDrawings);
                    }
                default:
                    throw new ArgumentException("نوع صاحب المرفق غير مدعوم");
            }
        }
    }
}
