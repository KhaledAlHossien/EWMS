using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Interfaces.CentralStudies
{
    public interface IStudyRequestService
    {
        /// <summary>مع الفرع وفرع الدراسة والموقع والمنشئ والتكليف والمشروع</summary>
        Task<StudyRequest?> GetByIdAsync(int id);

        /// <summary>branchLimit: null = كل الفروع، 0 = لا شيء، وإلا فرع واحد</summary>
        Task<(List<StudyRequest> Items, int Total)> SearchAsync(StudyDocumentFilterDto filter, int? branchLimit, int page, int pageSize);

        /// <summary>رقم رسمي مستخدم في طلب آخر غير شفهي (الطلبات الشفهية تشترك في XXX)</summary>
        Task<bool> NumberExistsAsync(string number, int? excludeRequestId = null);

        /// <summary>كود مشروع مستخدم في تكليف أو مشروع لطلب آخر (تكليف الطلب نفسه ومشروعه لا يُعدّان)</summary>
        Task<bool> ProjectCodeUsedElsewhereAsync(string code, int requestId);

        Task<StudyRequest> AddAsync(StudyRequest request);
        /// <summary>expectedRowVersion: نسخة السجل التي رآها المستخدم (null = بلا فحص)</summary>
        Task UpdateAsync(StudyRequest request, byte[]? expectedRowVersion = null);
        Task DeleteAsync(StudyRequest request);
        /// <summary>يلغي الطلب بقفل سطره: يرفض إن بقي له تكليف أو مشروع غير ملغى</summary>
        Task CancelAsync(StudyRequest request, StudyActivityLog activity, CancellationToken ct);

        /// <summary>سلسلة الدراسة كاملة من الطلب إلى المشروع</summary>
        Task<StudyChainDto> GetChainAsync(int requestId);

        /// <summary>
        /// المستندات المعتمدة التي لم يصدر مستندها التالي بعد (الطلب، التكليف، الرد، معاملة الديوان بموافقة مركزية، أمر البدء)،
        /// وآخر تغيير فيها قبل before — لاستدراك إشعار «الخطوة التالية» (StudyKit.CatchUpNextStepAsync)
        /// </summary>
        Task<List<(StudyEntityType Type, int Id)>> GetAwaitingNextStepAsync(DateTime before);
    }
}
