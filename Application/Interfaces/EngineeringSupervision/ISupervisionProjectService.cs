using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public interface ISupervisionProjectService
    {
        /// <summary>متتبَّع، بلا علاقات</summary>
        Task<SupervisionProject?> GetByIdAsync(int id);
        Task<SupervisionProject?> GetByStudyAsync(int studyProjectId);
        /// <summary>إسقاط مباشر بالأعداد وآخر تحديث؛ الأسماء العربية والأعلام يضعها المعالج</summary>
        Task<SupervisionProjectDto?> GetDtoAsync(int id);
        /// <param name="branchLimit">null = كل الفروع، 0 = لا شيء</param>
        /// <param name="viewerId">لفلتر «مشاريعي»</param>
        Task<(List<SupervisionProjectDto> Items, int Total)> SearchAsync(SupervisionProjectFilterDto filter, int? branchLimit, int viewerId, int page, int pageSize);
        /// <summary>قائمة اختيار: من يطابق الكود أو الاسم، بترتيب الكود</summary>
        Task<List<SupervisionProjectOptionDto>> GetOptionsAsync(string? search, int? branchLimit, int? branchId, int limit);
        Task<bool> CodeExistsAsync(int branchId, string code, int? excludeId = null);
        /// <summary>له جدول كميات أو عقود أو وثائق أو مرفقات (لا يُحذف)</summary>
        Task<bool> HasContentAsync(int projectId);
        Task AddAsync(SupervisionProject project);
        Task UpdateAsync(SupervisionProject project, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionProject project);

        /// <summary>المشاريع الجارية بآخر تحديث لكل منها</summary>
        Task<List<SupervisionStaleRow>> GetStaleRowsAsync();
        Task MarkStaleNotifiedAsync(int projectId, DateTime at);
    }
}
