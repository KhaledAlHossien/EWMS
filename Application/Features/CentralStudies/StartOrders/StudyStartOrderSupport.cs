using Application.Common;
using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Identity;
using Application.Interfaces.Organization;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.StartOrders
{
    /// <summary>الدوال المشتركة بين عمليات StartOrders (تحميل السجل، التحويل إلى DTO، الأعلام…) — منقولة من المعالج الواحد القديم</summary>
    public class StudyStartOrderSupport
    {
        private readonly IStudyStartOrderService _service;
        private readonly IStudyLookupService _lookups;
        private readonly IDepartmentService _departments;
        private readonly IUserService _users;
        private readonly StudyKit _kit;

        public StudyStartOrderSupport(IStudyStartOrderService service, IStudyLookupService lookups, IDepartmentService departments, IUserService users, StudyKit kit)
        {
            _service = service;
            _lookups = lookups;
            _departments = departments;
            _users = users;
            _kit = kit;
        }

        public async Task<StudyStartOrderDto> ToDtoAsync(StudyStartOrder e, Viewer viewer)
        {
            var dto = _kit.Mapper.Map<StudyStartOrderDto>(e);
            var inScope = StudyRules.InScope(viewer, e.Response.Assignment.Request.BranchId);
            // أمر بدء دراسة الفرع الجغرافي ومشروعها لموظفي التنسيق والارتباط (القسم المتابع للتكليف)
            var follower = StudyRules.RegionalFollowerOk(viewer, e.Response.Assignment);
            // وأمر بدء دراسة المركزية ومشروعها ليسا للتنسيق والارتباط (قرار المستخدم 2026-12-09)
            var issuer = follower && inScope && await _kit.CanIssueCentralDocumentAsync(viewer, e.Response.Assignment.Request);
            dto.CanEdit = issuer && viewer.Has("EditStudyStartOrder") && StudyRules.IsEditable(e.Status);
            dto.CanSubmit = dto.CanEdit;
            dto.CanDelete = issuer && viewer.Has("DeleteStudyStartOrder") && e.Status == StudyDocumentStatus.Draft;
            dto.CanCancel = inScope && viewer.Has(StudyPermissions.CancelDocuments)
                            && e.Status is not (StudyDocumentStatus.Draft or StudyDocumentStatus.Cancelled)
                            && (e.Project == null || e.Project.Status == StudyProjectStatus.Cancelled);
            dto.CanCreateProject = issuer && viewer.Has("CreateStudyProject") && e.Status == StudyDocumentStatus.Approved && e.Project == null;
            return dto;
        }

        /// <summary>
        /// القسم المختص ومنسق المشروع والمهندسون من فرع الدراسة. أمر بدء دراسة الفرع الجغرافي (قرار المستخدم 2026-11-29) يصدره
        /// التنسيق والارتباط: القسم المختص هو القسم المتابع للتكليف، والمدير رئيس قسم التنسيق والارتباط، والمهندسون اختياريون
        /// (مهندسو الفرع الجغرافي ليسوا في النظام).
        /// </summary>
        public async Task ValidateAsync(StudyStartOrderFormDto dto, StudyAssignment assignment)
        {
            var branchId = assignment.Request.BranchId;
            var department = await _departments.GetByIdAsync(dto.CompetentDepartmentId) ?? throw new KeyNotFoundException("القسم المختص غير موجود");
            if (department.BranchId != branchId)
                throw new InvalidOperationException("القسم المختص يجب أن يكون من أقسام فرع الطلب");

            var regional = StudyRules.IsRegional(assignment.Request);
            if (regional && dto.CompetentDepartmentId != assignment.FollowingDepartmentId)
                throw new InvalidOperationException("القسم المختص في أمر بدء دراسة الفرع الجغرافي هو قسم التنسيق والارتباط المتابع للتكليف");
            // أمر بدء الدراسة المركزية: القسم المختص من الأقسام الإدارية فقط (إدارة المشاريع وإدارة التصميم) — طلب المستخدم 2026-12-15
            if (!regional && !DepartmentKinds.CanBeCentralCompetent(department.Kind))
                throw new InvalidOperationException(DepartmentKinds.CentralCompetentOnly);

            // المدير من خارج النظام (اسم) لا يُقارن بالمستخدمين، في المسارين؛ الموظف يُفحص كما هو
            if (dto.ProjectManagerUserId is int managerId)
            {
                if (regional && !(await _kit.CoordinationHeadsAsync(branchId)).Any(u => u.Id == managerId))
                    throw new InvalidOperationException(
                        "منسق مشروع الفرع الجغرافي هو رئيس قسم التنسيق والارتباط: من يملك صلاحية «التوقيع بصفة التنسيق والارتباط» في فرع الدراسة");
                StudyRules.EnsureBranchEmployee(await _users.GetByIdAsync(managerId), branchId, "منسق المشروع");
            }

            foreach (var engineerId in dto.Engineers.Select(e => e.EngineerUserId).Distinct())
                StudyRules.EnsureBranchEmployee(await _users.GetByIdAsync(engineerId), branchId, "أحد المهندسين");
            var disciplineIds = dto.Engineers.Select(e => e.DisciplineId).Distinct().ToList();
            if (disciplineIds.Count > 0 && await _lookups.CountActiveDisciplinesAsync(disciplineIds) != disciplineIds.Count)
                throw new KeyNotFoundException("أحد الاختصاصات غير موجود أو غير فعّال");
        }

        /// <summary>اسم الموظف لسطر سجل النشاط (null بلا موظف)</summary>
        public async Task<string?> EmployeeNameAsync(int? userId) =>
            userId is int id ? (await _users.GetByIdAsync(id))?.FullName : null;

        public async Task<StudyStartOrder> LoadAsync(int id, Viewer viewer)
        {
            var entity = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("أمر البدء غير موجود");
            StudyRules.EnsureInScope(viewer, entity.Response.Assignment.Request.BranchId);
            return entity;
        }

        public async Task<StudyStartOrderDto> DetailAsync(int id, Viewer viewer)
        {
            var entity = await LoadAsync(id, viewer);
            var dto = await ToDtoAsync(entity, viewer);
            dto.Chain = await _kit.ChainAsync(entity.Response.Assignment.RequestId);
            dto.Approvals = await _kit.ApprovalsAsync(ApprovalOwner.Of(entity));
            await _kit.AddWhoIsNextAsync(dto, StudyEntityType.StartOrder, entity.Id, ApprovalOwner.Of(entity));
            return dto;
        }

        /// <summary>الحقول + مزامنة المهندسين بمعرّفهم (مفتاح مركّب) واستبدال الموارد</summary>
        public static void Apply(StudyStartOrderFormDto dto, StudyStartOrder e)
        {
            e.CompetentDepartmentId = dto.CompetentDepartmentId;
            (e.ProjectManagerUserId, e.ExternalManagerName) = StudyRules.ManagerChoice(dto.ProjectManagerUserId, dto.ExternalManagerName);
            if (e.ProjectManagerUserId != null) e.ExternalManagerName = null;
            e.OrderDate = dto.OrderDate.Date;
            e.StudyStartDate = dto.StudyStartDate.Date;
            e.StudyDeadline = dto.StudyDeadline.Date;

            var engineerIds = dto.Engineers.Select(x => x.EngineerUserId).ToHashSet();
            e.Engineers.RemoveAll(x => !engineerIds.Contains(x.EngineerUserId));
            foreach (var en in dto.Engineers)
            {
                var row = e.Engineers.FirstOrDefault(x => x.EngineerUserId == en.EngineerUserId);
                if (row == null) e.Engineers.Add(row = new StartOrderEngineer { EngineerUserId = en.EngineerUserId });
                row.DisciplineId = en.DisciplineId;
            }

            e.Resources.Clear();
            e.Resources.AddRange(dto.Resources.Select(x => new StartOrderResource
            {
                Item = x.Item.Trim(),
                Quantity = x.Quantity,
                Note = StudyRules.Clean(x.Note)
            }));
        }
    }
}
