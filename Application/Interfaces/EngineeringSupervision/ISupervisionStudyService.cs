using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// منفذ القراءة إلى فرع الدراسات: الدراسات المسلَّمة وبياناتها الأساسية. لا يتقيّد بفرع الدراسة (الإشراف فرع آخر)،
    /// ولذلك لا يعيد كلفة ولا مراسلة.
    /// </summary>
    public interface ISupervisionStudyService
    {
        /// <summary>الدراسات المكتملة التي لا مشروع إشراف لها (الأحدث تسليماً أولاً)</summary>
        Task<(List<SupervisionReadyStudyDto> Items, int Total)> SearchReadyAsync(SupervisionReadyStudyFilterDto filter, int page, int pageSize);
        Task<SupervisionStudyForOpening?> GetForOpeningAsync(int studyProjectId);
        /// <summary>رأس ملف الدراسة (بلا المخططات ولا الملفات)، ووقت إحالتها إلى الجودة لمعرفة تقرير جولتها الحالية</summary>
        Task<(SupervisionStudyPackageDto Package, DateTime? QualityReferredAt)?> GetPackageHeaderAsync(int studyProjectId);
    }
}
