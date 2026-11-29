using Application.Common;
using Application.DTOs.Response;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Requests
{
    /// <summary>الدوال المشتركة بين عمليات Requests (تحميل السجل، التحويل إلى DTO، الأعلام…) — منقولة من المعالج الواحد القديم</summary>
    public class StudyRequestSupport
    {
        private readonly IStudyRequestService _service;
        private readonly ISiteService _sites;
        private readonly IStudyLookupService _lookups;
        private readonly StudyKit _kit;

        public StudyRequestSupport(IStudyRequestService service, ISiteService sites, StudyKit kit, IStudyLookupService lookups)
        {
            _service = service;
            _sites = sites;
            _kit = kit;
            _lookups = lookups;
        }

        /// <summary>coordinationStaff: المستخدم من موظفي التنسيق والارتباط (StudyKit.IsCoordinationStaffAsync) — يصدر تكليف دراسة الفرع الجغرافي</summary>
        public StudyRequestDto ToDto(StudyRequest entity, Viewer viewer, bool coordinationStaff)
        {
            var dto = _kit.Mapper.Map<StudyRequestDto>(entity);
            var inScope = StudyRules.InScope(viewer, entity.BranchId);
            dto.CanEdit = inScope && viewer.Has("EditStudyRequest") && StudyRules.IsEditable(entity.Status);
            dto.CanSubmit = dto.CanEdit;
            dto.CanDelete = inScope && viewer.Has("DeleteStudyRequest") && entity.Status == StudyDocumentStatus.Draft;
            dto.CanCancel = inScope && viewer.Has(StudyPermissions.CancelDocuments)
                            && entity.Status != StudyDocumentStatus.Cancelled && entity.Status != StudyDocumentStatus.Draft
                            && (entity.Assignment == null || entity.Assignment.Status == StudyDocumentStatus.Cancelled)
                            && (entity.Project == null || entity.Project.Status == StudyProjectStatus.Cancelled);
            // الخطوة التالية في المسارين التكليف الداخلي؛ تكليف دراسة الفرع الجغرافي يصدره موظفو التنسيق والارتباط.
            // مشروع فرع جغرافي قديم أُنشئ بالإحالة المباشرة (بلا تكليف) يمنع تكليفاً جديداً ما دام قائماً.
            var approved = inScope && entity.Status == StudyDocumentStatus.Approved;
            dto.CanCreateAssignment = approved && viewer.Has("CreateStudyAssignment") && entity.Assignment == null
                                      && (entity.Project == null || entity.Project.Status == StudyProjectStatus.Cancelled)
                                      && (!StudyRules.IsRegional(entity) || coordinationStaff);
            // الرقم الرسمي لطلب شفهي يُسجَّل في أي وقت ما لم يُلغَ الطلب (في المسودة يكفي التعديل العادي أيضاً)
            dto.CanSetOfficialNumber = inScope && viewer.Has("EditStudyRequest") && entity.IsVerbal
                                       && entity.Status != StudyDocumentStatus.Cancelled;
            return dto;
        }

        public const string DuplicateNumber = "رقم طلب الدراسة «{0}» مستخدم في طلب آخر — تحقق من الرقم الوارد من الديوان المركزي";

        /// <summary>
        /// فرع الدراسة المختار في الطلب: ضمن حدود المستخدم (منه فرع الطلب في النظام)، وفعّال ما لم يكن هو المحفوظ في الطلب.
        /// </summary>
        public async Task<StudyBranch> StudyBranchAsync(int studyBranchId, Viewer viewer, StudyRequest? current = null)
        {
            var studyBranch = await _lookups.GetStudyBranchAsync(studyBranchId)
                ?? throw new KeyNotFoundException("فرع الدراسة غير موجود");
            StudyRules.EnsureInScope(viewer, studyBranch.BranchId);
            if (current?.StudyBranchId != studyBranch.Id && !studyBranch.IsActive)
                throw new InvalidOperationException("فرع الدراسة معطّل — اختر فرعاً فعّالاً");
            return studyBranch;
        }

        public async Task EnsureSiteAsync(int? siteId)
        {
            if (siteId is int id && !await _sites.ExistsAsync(id))
                throw new KeyNotFoundException("الموقع المحدد غير موجود في سجل المواقع");
        }

        public async Task<(string Name, string Code)> BeneficiaryAsync(int? id, StudyRequest? current = null)
        {
            if (id is not int selected || selected <= 0)
                throw new InvalidOperationException("اختر الجهة المستفيدة الرئيسية من القائمة");
            var beneficiary = await _lookups.GetBeneficiaryAsync(selected)
                ?? throw new KeyNotFoundException("الجهة المستفيدة غير موجودة");
            var code = StudyRules.Clean(beneficiary.Code)
                ?? throw new InvalidOperationException("رمز الجهة المستفيدة غير محدد — أكمله من إعدادات الدراسات");
            if (current?.MainBeneficiaryId != selected && !beneficiary.IsActive)
                throw new InvalidOperationException("الجهة المستفيدة معطلة — اختر جهة فعالة");
            // يبقى اسم المستند السابق، ويؤخذ الرمز دائماً من الجهة المختارة.
            return (current?.MainBeneficiaryId == selected ? current.MainBeneficiary : beneficiary.Name, code);
        }

        public static void Normalize(StudyRequest e)
        {
            // الطلب الشفهي رقمه XXX دائماً (يُتجاهل ما أُرسل) إلى أن يُسجَّل رقمه الرسمي
            e.RequestNumber = e.IsVerbal ? StudyRules.VerbalRequestNumber : (e.RequestNumber ?? string.Empty).Trim();
            e.MainBeneficiary = e.MainBeneficiary.Trim();
            e.SubBeneficiary = StudyRules.Clean(e.SubBeneficiary);
            e.DiwanRequestNumber = StudyRules.Clean(e.DiwanRequestNumber);
            e.MinistryArchiveNumber = StudyRules.Clean(e.MinistryArchiveNumber);
            e.AdminArchiveNumber = StudyRules.Clean(e.AdminArchiveNumber);
            e.BeneficiaryArchiveNumber = StudyRules.Clean(e.BeneficiaryArchiveNumber);
            e.EntityCode = StudyRules.Clean(e.EntityCode);
            e.Area = StudyRules.Clean(e.Area);
            e.CityOrVillage = StudyRules.Clean(e.CityOrVillage);
            e.PropertyNature = StudyRules.Clean(e.PropertyNature);
            e.FollowerName = StudyRules.Clean(e.FollowerName);
            e.FollowerPhone = StudyRules.Clean(e.FollowerPhone);   // رقم المتابع نص كما أُدخل (لم يعد رقم هاتف يُوحَّد)
            e.Notes = StudyRules.Clean(e.Notes);
            e.GovernorateCode = e.GovernorateCode.Trim().ToUpperInvariant();
            e.MinistryArchiveDate = e.MinistryArchiveDate?.Date;
            e.AdminArchiveDate = e.AdminArchiveDate?.Date;
            e.AddedDate = e.AddedDate?.Date;
        }

        public async Task<StudyRequest> LoadAsync(int id, Viewer viewer)
        {
            var entity = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("الطلب غير موجود");
            StudyRules.EnsureInScope(viewer, entity.BranchId);
            return entity;
        }

        public async Task<StudyRequestDto> DetailAsync(int id, Viewer viewer)
        {
            var entity = await LoadAsync(id, viewer);
            var dto = ToDto(entity, viewer, await _kit.IsCoordinationStaffAsync());
            dto.Chain = await _kit.ChainAsync(entity.Id);
            await _kit.AddWhoIsNextAsync(dto, StudyEntityType.Request, entity.Id);
            return dto;
        }
    }
}
