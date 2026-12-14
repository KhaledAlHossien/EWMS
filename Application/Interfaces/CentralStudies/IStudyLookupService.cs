using Application.DTOs.Response.CentralStudies;
using Domain.Entities.CentralStudiesBranch;

namespace Application.Interfaces.CentralStudies
{
    /// <summary>قوائم فرع الدراسات: أفرع الدراسات، أنواع المرفقات، الاختصاصات الهندسية، الجهات المستفيدة</summary>
    public interface IStudyLookupService
    {
        /// <summary>أفرع الدراسات مع فرعها في النظام — branchLimit: حدّ المستخدم (null = كل الفروع)، branchId: تصفية اختيارية</summary>
        Task<List<StudyBranch>> GetStudyBranchesAsync(int? branchLimit, int? branchId, bool activeOnly);
        Task<StudyBranch?> GetStudyBranchAsync(int id);
        Task<bool> StudyBranchCodeExistsAsync(int branchId, int code, int? excludeId = null);
        Task<bool> StudyBranchNameExistsAsync(int branchId, string name, int? excludeId = null);
        /// <summary>أفرع الدراسات المستعملة في طلبات (لا يتغير رمزها ولا مسارها ولا تُحذف)</summary>
        Task<HashSet<int>> StudyBranchesInUseAsync(IEnumerable<int> ids);

        Task<List<StudyAttachmentType>> GetAttachmentTypesAsync(bool activeOnly);
        Task<StudyAttachmentType?> GetAttachmentTypeAsync(int id);
        Task<bool> AttachmentTypeNameExistsAsync(string name, int? excludeId = null);
        Task<bool> AttachmentTypeInUseAsync(int id);

        Task<List<EngineeringDiscipline>> GetDisciplinesAsync(bool activeOnly);
        Task<EngineeringDiscipline?> GetDisciplineAsync(int id);
        Task<bool> DisciplineNameExistsAsync(string name, int? excludeId = null);
        Task<bool> DisciplineInUseAsync(int id);
        /// <summary>عدد الاختصاصات الفعّالة الموجودة من المعرّفات المعطاة</summary>
        Task<int> CountActiveDisciplinesAsync(IEnumerable<int> ids);

        Task<List<StudyBeneficiary>> GetBeneficiariesAsync(bool activeOnly);
        Task<StudyBeneficiary?> GetBeneficiaryAsync(int id);
        Task<bool> BeneficiaryNameExistsAsync(string name, int? excludeId = null);
        Task<bool> BeneficiaryCodeExistsAsync(string code, int? excludeId = null);
        Task<bool> BeneficiaryInUseAsync(int id);
        /// <summary>للجهة الرئيسية جهات فرعية (لا تُحذف قبلها)</summary>
        Task<bool> BeneficiaryHasSubsAsync(int id);

        /// <summary>الجهات الفرعية مع جهتها الرئيسية — mainBeneficiaryId يصفّي، وactiveOnly = الفعّالة التي جهتها الرئيسية فعّالة</summary>
        Task<List<StudySubBeneficiary>> GetSubBeneficiariesAsync(int? mainBeneficiaryId, bool activeOnly);
        Task<StudySubBeneficiary?> GetSubBeneficiaryAsync(int id);
        Task<bool> SubBeneficiaryNameExistsAsync(int mainBeneficiaryId, string name, int? excludeId = null);
        /// <summary>الجهات الفرعية المختارة في طلبات</summary>
        Task<HashSet<int>> SubBeneficiariesInUseAsync(IEnumerable<int> ids);

        /// <summary>موظفو الفرع النشطون (اختيارياً قسم واحد منه) بالاسم والقسم والمكتب فقط</summary>
        Task<List<StudyEmployeeDto>> GetEmployeesAsync(int branchId, int? departmentId);

        Task AddAsync<T>(T entity) where T : class;
        Task RemoveAsync<T>(T entity) where T : class;
        Task SaveAsync();
    }
}
