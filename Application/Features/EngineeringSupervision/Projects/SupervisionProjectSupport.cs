using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.CentralStudies;
using Application.Features.EngineeringSupervision.FollowUp;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.DeviceInventory;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Identity;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;

namespace Application.Features.EngineeringSupervision.Projects
{
    /// <summary>
    /// ما تتشاركه عمليات مشاريع الإشراف: التحميل بالحدّ، الهوية (من الدراسة أو من النموذج)، فحص ما يشير إليه المشروع،
    /// والـ DTO بأسمائه وأعلامه.
    /// </summary>
    public class SupervisionProjectSupport
    {
        private readonly ISupervisionProjectService _service;
        private readonly ISupervisionExecutingBranchService _executingBranches;
        private readonly ISupervisionActivityLogService _log;
        private readonly IStudyLookupService _studyLookups;
        private readonly ISiteService _sites;
        private readonly IUserService _users;
        private readonly SupervisionFollowUpSupport _followUp;
        private readonly SupervisionKit _kit;

        public SupervisionProjectSupport(ISupervisionProjectService service, ISupervisionExecutingBranchService executingBranches,
            ISupervisionActivityLogService log, IStudyLookupService studyLookups, ISiteService sites, IUserService users,
            SupervisionFollowUpSupport followUp, SupervisionKit kit)
        {
            _followUp = followUp;
            _service = service;
            _executingBranches = executingBranches;
            _log = log;
            _studyLookups = studyLookups;
            _sites = sites;
            _users = users;
            _kit = kit;
        }

        public async Task<SupervisionProject> LoadAsync(int id, Viewer viewer)
        {
            var project = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("مشروع الإشراف غير موجود");
            SupervisionRules.EnsureInScope(viewer, project.BranchId);
            return project;
        }

        // ════════════════════ الهوية ════════════════════

        /// <summary>من الدراسة المسلَّمة: لا يُؤخذ شيء منها من النموذج</summary>
        public static void CopyIdentity(SupervisionReadyStudyDto study, SupervisionProject project)
        {
            project.StudyProjectId = study.StudyProjectId;
            project.StudyVersion = study.Version;
            project.Code = study.Code;
            project.Name = study.Name;
            project.OwnerBeneficiaryId = study.OwnerBeneficiaryId;
            project.OwnerName = study.OwnerName;
            project.SubBeneficiaryId = study.SubBeneficiaryId;
            project.SubOwnerName = study.SubOwnerName;
            project.GovernorateCode = study.GovernorateCode;
            project.Area = SupervisionRules.Clean(study.Area) ?? SupervisionRules.Clean(study.CityOrVillage);
            project.WorkType = (StudyWorkType)study.WorkType;
        }

        /// <summary>
        /// من النموذج لمشروع بلا دراسة (الإلزامي فحصه SupervisionProjectIdentityValidator). الجهة التي لم تتغيّر تبقى باسمها المحفوظ
        /// وقت الفتح ولو عُطّلت أو أُعيدت تسميتها.
        /// </summary>
        public async Task ApplyIdentityAsync(SupervisionProjectFormDto dto, SupervisionProject project)
        {
            int? ownerId = dto.OwnerBeneficiaryId is > 0 ? dto.OwnerBeneficiaryId : null;
            var owner = dto.OwnerName?.Trim();
            if (ownerId is int id)
            {
                var beneficiary = await _studyLookups.GetBeneficiaryAsync(id) ?? throw new KeyNotFoundException("الجهة المالكة غير موجودة في القائمة");
                var unchanged = project.OwnerBeneficiaryId == id;
                if (!unchanged && !beneficiary.IsActive) throw new InvalidOperationException("الجهة المالكة معطّلة — اختر جهة فعّالة");
                owner = unchanged ? project.OwnerName : beneficiary.Name;
            }

            int? subId = dto.SubBeneficiaryId is > 0 ? dto.SubBeneficiaryId : null;
            var sub = SupervisionRules.Clean(dto.SubOwnerName);
            if (subId is int childId)
            {
                var beneficiary = await _studyLookups.GetSubBeneficiaryAsync(childId) ?? throw new KeyNotFoundException("الجهة الفرعية غير موجودة في القائمة");
                if (beneficiary.MainBeneficiaryId != ownerId) throw new InvalidOperationException("الجهة الفرعية المختارة لا تتبع الجهة المالكة — اختر من جهاتها الفرعية");
                var unchanged = project.SubBeneficiaryId == childId;
                if (!unchanged && !beneficiary.IsActive) throw new InvalidOperationException("الجهة الفرعية معطّلة — اختر جهة فعّالة");
                sub = unchanged ? project.SubOwnerName : beneficiary.Name;
            }

            project.Code = dto.Code!.Trim();
            project.Name = dto.Name!.Trim();
            project.OwnerBeneficiaryId = ownerId;
            project.OwnerName = owner!;
            project.SubBeneficiaryId = subId;
            project.SubOwnerName = sub;
            project.GovernorateCode = dto.GovernorateCode!.Trim().ToUpperInvariant();
            project.Area = SupervisionRules.Clean(dto.Area);
            project.WorkType = (StudyWorkType)dto.WorkType;
        }

        /// <summary>أمر التنفيذ والعقد مع الجهة المالكة والملاحظات: تُدخل وتُعدَّل في كل مشروع</summary>
        public static void ApplyDetails(SupervisionProjectFormDto dto, SupervisionProject project)
        {
            project.ExecutionOrderNumber = dto.ExecutionOrderNumber.Trim();
            project.ExecutionOrderDate = dto.ExecutionOrderDate.Date;
            project.OwnerContractNumber = SupervisionRules.Clean(dto.OwnerContractNumber);
            project.OwnerContractDate = dto.OwnerContractDate?.Date;
            project.Notes = SupervisionRules.Clean(dto.Notes);
        }

        // ════════════════════ ما يشير إليه المشروع ════════════════════

        public async Task EnsureCodeFreeAsync(int branchId, string code, int? excludeId = null)
        {
            if (await _service.CodeExistsAsync(branchId, code, excludeId))
                throw new InvalidOperationException($"كود المشروع «{code}» مستخدم في مشروع إشراف آخر");
        }

        /// <summary>من قائمة فرع الإشراف نفسه، وفعّال ما لم يكن هو المحفوظ</summary>
        public async Task<int> ExecutingBranchAsync(int id, int branchId, int? current = null)
        {
            var executing = await _executingBranches.GetByIdAsync(id) ?? throw new KeyNotFoundException("الفرع التنفيذي غير موجود");
            if (executing.BranchId != branchId) throw new InvalidOperationException("الفرع التنفيذي ليس من قائمة فرع الإشراف");
            if (!executing.IsActive && executing.Id != current)
                throw new InvalidOperationException($"الفرع التنفيذي «{executing.Name}» معطّل — اختر فرعاً فعّالاً");
            return executing.Id;
        }

        public async Task<int?> SiteAsync(int? id)
        {
            if (id is not > 0) return null;
            if (!await _sites.ExistsAsync(id.Value)) throw new KeyNotFoundException("الموقع المحدد غير موجود في سجل المواقع");
            return id;
        }

        /// <summary>موظف نشط من فرع الإشراف؛ المتابع المحفوظ يبقى ولو عُطّل حسابه أو نُقل حتى يُختار غيره</summary>
        public async Task<int?> FollowerAsync(int? id, int branchId, int? current = null)
        {
            if (id is not > 0) return null;
            if (id != current) SupervisionRules.EnsureBranchEmployee(await _users.GetByIdAsync(id.Value), branchId, "الموظف المتابع");
            return id;
        }

        /// <summary>إشعار المتابع الجديد (إلا إن اختار نفسه)</summary>
        public async Task NotifyFollowerAsync(SupervisionProject project, Viewer viewer)
        {
            if (project.FollowerUserId is not int follower || follower == viewer.Id) return;
            await _kit.NotifyAsync([follower], NotificationType.SupervisionProjectAssigned, "كُلّفت بمتابعة مشروع إشراف",
                $"{project.Code} — {project.Name}: تصلك تنبيهاته (مدد العقود والكفالات والزيارات والملاحظات وانقطاع التحديث)", project.Id, DateTime.Now);
        }

        // ════════════════════ الـ DTO ════════════════════

        /// <summary>الأسماء العربية والأعلام (القائمة والتفاصيل)</summary>
        public async Task<SupervisionProjectDto> CompleteAsync(SupervisionProjectDto dto, Viewer viewer, DateTime now)
        {
            var status = (SupervisionProjectStatus)dto.Status;
            var settings = await _kit.SettingsAsync(dto.BranchId);
            dto.StatusName = SupervisionRules.Name(status);
            dto.WorkTypeName = StudyRules.Name((StudyWorkType)dto.WorkType);
            dto.GovernorateName = Governorates.NameOf(dto.GovernorateCode);
            dto.HasNewerStudyVersion = dto.StudyCurrentVersion > dto.StudyVersion;
            dto.IsStale = SupervisionRules.IsStale(status, dto.LastActivityAt, settings.StaleProjectDays, now);

            var open = SupervisionRules.IsOpen(status);
            bool Can(string permission) => SupervisionRules.Can(viewer, permission, dto.BranchId);
            dto.CanEdit = open && Can(SupervisionPermissions.EditProject);
            dto.CanDelete = dto.TendersCount == 0 && dto.ContractsCount == 0 && dto.CurrentBoqId == null && dto.AttachmentsCount == 0 && dto.DocumentsCount == 0
                && Can(SupervisionPermissions.DeleteProject);
            dto.CanViewStudyFiles = dto.StudyProjectId != null && Can(SupervisionPermissions.ViewStudyFiles);
            dto.CanImportBoq = open && Can(SupervisionPermissions.ImportBoq);
            dto.CanAddContract = open && Can(SupervisionPermissions.CreateContract);
            dto.CanAddTender = open && Can(SupervisionPermissions.CreateTender);
            dto.CanAddDocument = open && Can(SupervisionPermissions.CreateDocument);
            dto.AllowedStatuses = Can(SupervisionPermissions.ChangeProjectStatus)
                ? Enum.GetValues<SupervisionProjectStatus>()
                    .Where(to => SupervisionRules.CanMove(status, to)
                        && SupervisionRules.MoveProblem(to, dto.OpenTendersCount, dto.OpenContractsCount, dto.ExecutedContractsCount, dto.HeldGuaranteesCount) == null)
                    .Select(to => (int)to).ToList()
                : [];
            return dto;
        }

        /// <summary>التفاصيل: ومعها متابعة التنفيذ وسبب آخر تغيير للحالة من سجل النشاط</summary>
        public async Task<SupervisionProjectDto> DetailAsync(int id, Viewer viewer)
        {
            var dto = await _service.GetDtoAsync(id) ?? throw new KeyNotFoundException("مشروع الإشراف غير موجود");
            var now = DateTime.Now;
            await CompleteAsync(dto, viewer, now);
            await _followUp.AddAsync([dto], viewer, now);
            if (await _log.GetLastAsync(SupervisionEntityType.Project, id, SupervisionLogAction.StatusChanged) is { } last)
            {
                dto.StatusReason = last.Details;
                dto.StatusChangedAt = last.CreatedAt;
            }
            return dto;
        }
    }
}
