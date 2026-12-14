using Domain.Entities.CentralStudiesBranch;

namespace Application.Interfaces.CentralStudies
{
    /// <summary>سجل الدراسة (إلحاقي)</summary>
    public interface IStudyActivityLogService
    {
        Task AddAsync(StudyActivityLog log);
        /// <summary>صفحة من سجل الدراسة (الأحدث أولاً) مع اسم المنفّذ فقط — إسقاط مباشر بلا كيانات</summary>
        /// <param name="projectId">مع <paramref name="visibleTasks"/>: سجل بحدّ الرؤية — تُخفى أحداث المشروع والمراحل والفريق ومرفقات المشروع،
        /// وتبقى مهام يحققها الشرط فقط (مهمة محذوفة لا يُعرف صاحب رؤيتها فتُخفى)؛ أحداث الوثائق والمخططات كما هي</param>
        Task<(List<Application.DTOs.Response.CentralStudies.StudyActivityLogDto> Items, int Total)> GetForRequestAsync(
            int requestId, int page, int pageSize, int? projectId = null,
            System.Linq.Expressions.Expression<Func<StageTask, bool>>? visibleTasks = null);
    }
}
