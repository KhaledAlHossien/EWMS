using Application.Common;
using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Organization;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Assignments
{
    /// <summary>الدوال المشتركة بين عمليات Assignments (تحميل السجل، التحويل إلى DTO، الأعلام…) — منقولة من المعالج الواحد القديم</summary>
    public class StudyAssignmentSupport
    {
        private readonly IStudyAssignmentService _service;
        private readonly IDepartmentService _departments;
        private readonly StudyKit _kit;

        public StudyAssignmentSupport(IStudyAssignmentService service, IDepartmentService departments, StudyKit kit)
        {
            _service = service;
            _departments = departments;
            _kit = kit;
        }

        public async Task<StudyAssignmentDto> ToDtoAsync(StudyAssignment e, Viewer viewer)
        {
            var dto = _kit.Mapper.Map<StudyAssignmentDto>(e);
            var inScope = StudyRules.InScope(viewer, e.Request.BranchId);
            // التكليف في المسارين لحاملي صلاحيته في فرع الدراسة (إدارة المشاريع) — قرار المستخدم 2026-12-01؛
            // وتكليف دراسة المركزية ليس لقسم التنسيق والارتباط — قرار المستخدم 2026-12-09
            var issuer = inScope && await _kit.CanIssueCentralDocumentAsync(viewer, e.Request);
            dto.CanEdit = issuer && viewer.Has("EditStudyAssignment") && StudyRules.IsEditable(e.Status);
            dto.CanSubmit = dto.CanEdit;
            dto.CanDelete = issuer && viewer.Has("DeleteStudyAssignment") && e.Status == StudyDocumentStatus.Draft;
            dto.CanCancel = inScope && viewer.Has(StudyPermissions.CancelDocuments)
                            && e.Status is not (StudyDocumentStatus.Draft or StudyDocumentStatus.Cancelled)
                            && (e.Response == null || e.Response.Status == StudyDocumentStatus.Cancelled);
            // الرد يكتبه موظفو القسم المتابع للتكليف وحدهم (والصلاحية تفتح العملية فقط)
            dto.CanCreateResponse = inScope && viewer.Has("CreateStudyResponse")
                                    && StudyRules.InDepartment(viewer, e.FollowingDepartmentId)
                                    && e.Status == StudyDocumentStatus.Approved && e.Response == null;
            return dto;
        }

        public async Task EnsureDepartmentAsync(int departmentId, int branchId)
        {
            var department = await _departments.GetByIdAsync(departmentId)
                ?? throw new KeyNotFoundException("القسم المتابع غير موجود");
            if (department.BranchId != branchId)
                throw new InvalidOperationException("القسم المتابع يجب أن يكون من أقسام فرع الطلب");
        }

        /// <summary>
        /// تكليف دراسة الفرع الجغرافي: قسم الدراسات في الفرع ليس في النظام، فالقسم المتابع قسم التنسيق والارتباط (أقسام رؤسائه)
        /// وهو من يعبّئ الرد نيابةً عن الفرع (قرار المستخدم 2026-11-29). أما التكليف نفسه فتصدره إدارة المشاريع كالمركزية
        /// (حاملو صلاحية التكليف في الفرع — قرار المستخدم 2026-12-01). المركزية بلا قيد على القسم المتابع.
        /// </summary>
        public async Task EnsureRegionalFollowingAsync(StudyRequest request, int followingDepartmentId)
        {
            if (!StudyRules.IsRegional(request)) return;
            var departments = await _kit.CoordinationDepartmentsAsync(request.BranchId);
            if (departments.Count == 0)
                throw new InvalidOperationException(
                    "لا رئيس لقسم التنسيق والارتباط في فرع الدراسة — امنح رئيس القسم صلاحية «التوقيع بصفة التنسيق والارتباط» أولاً");
            if (!departments.Contains(followingDepartmentId))
                throw new InvalidOperationException(
                    $"القسم المتابع لدراسة فرع {request.StudyBranch.Name} هو قسم التنسيق والارتباط، فهو من يعبّئ الرد نيابةً عن الفرع");
        }

        public async Task<string> NewProjectCodeAsync(StudyRequest request, DateTime assignmentDate, string? adminArchiveNumber)
        {
            var code = StudyRules.FormatProjectCode(request, assignmentDate, adminArchiveNumber);
            if (await _service.ProjectCodeExistsAsync(code))
                throw new InvalidOperationException($"كود المشروع «{code}» مستخدم في تكليف أو مشروع آخر — تحقق من رقم أرشيف ديوان الإدارة وتاريخ التكليف");
            return code;
        }

        /// <summary>
        /// كود التكليف بعد تعديل المسودة: يتبع سنة التكليف الجديدة. رقم الأرشيف من الطلب، أو المدخل الآن، أو المحفوظ في الكود الحالي.
        /// الكود القديم الذي لا يطابق الصيغة (أُدخل يدوياً قبل التوليد) يبقى كما هو ما لم يُدخل رقم أرشيف.
        /// </summary>
        public async Task<string?> RefreshProjectCodeAsync(StudyAssignment assignment, DateTime assignmentDate, string? adminArchiveNumber)
        {
            var request = assignment.Request;
            var archive = StudyRules.Clean(request.AdminArchiveNumber) ?? StudyRules.Clean(adminArchiveNumber)
                ?? StudyRules.ArchiveNumberFromCode(request, assignment.AssignmentDate, assignment.ProjectCode);
            if (archive == null) return assignment.ProjectCode;
            var code = StudyRules.FormatProjectCode(request, assignmentDate, archive);
            if (code != assignment.ProjectCode && await _service.ProjectCodeExistsAsync(code, assignment.Id))
                throw new InvalidOperationException($"كود المشروع «{code}» مستخدم في تكليف أو مشروع آخر — تحقق من رقم أرشيف ديوان الإدارة وتاريخ التكليف");
            return code;
        }

        public async Task<StudyAssignment> LoadAsync(int id, Viewer viewer)
        {
            var entity = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("التكليف غير موجود");
            StudyRules.EnsureInScope(viewer, entity.Request.BranchId);
            return entity;
        }

        public async Task<StudyAssignmentDto> DetailAsync(int id, Viewer viewer)
        {
            var entity = await LoadAsync(id, viewer);
            var dto = await ToDtoAsync(entity, viewer);
            dto.Chain = await _kit.ChainAsync(entity.RequestId);
            dto.Approvals = await _kit.ApprovalsAsync(ApprovalOwner.Of(entity));
            await _kit.AddWhoIsNextAsync(dto, StudyEntityType.Assignment, entity.Id, ApprovalOwner.Of(entity));
            return dto;
        }

        public static void Apply(StudyAssignmentFormDto dto, StudyAssignment e)
        {
            e.FollowingDepartmentId = dto.FollowingDepartmentId;
            e.AssignmentDate = dto.AssignmentDate.Date;
            e.AllocatedBudget = dto.AllocatedBudget;
            e.BeneficiaryBudget = dto.BeneficiaryBudget;
            e.ScopeSummary = dto.ScopeSummary.Trim();
            e.NeedsTechnicalEvaluation = dto.NeedsTechnicalEvaluation;
            e.NeedsResourceEstimate = dto.NeedsResourceEstimate;
            e.NeedsPreliminaryBudget = dto.NeedsPreliminaryBudget;
            e.NeedsFinalRecommendation = dto.NeedsFinalRecommendation;
            e.ReferralDate = dto.ReferralDate.Date;
            e.ResponseDeadline = dto.ResponseDeadline.Date;
            e.Priority = (StudyPriority)dto.Priority;
        }
    }
}
