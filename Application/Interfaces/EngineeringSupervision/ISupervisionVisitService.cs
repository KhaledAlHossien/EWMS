using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>تفاصيل الزيارات وكشوف لجان الجودة (رؤوسها في ISupervisionDocumentService، وملاحظاتها في ISupervisionFindingService)</summary>
    public interface ISupervisionVisitService
    {
        /// <summary>يحمّل فحوص الزيارة متتبَّعة (لاستبدالها أو حذفها)</summary>
        Task LoadChecksAsync(SupervisionVisit visit);
        /// <param name="staffId">زيارات هذا الموظف وحدها</param>
        Task<(List<int> Ids, int Total)> SearchAsync(SupervisionVisitFilterDto filter, int? branchLimit, int? staffId, DateTime now, int page, int pageSize);
        /// <summary>تفاصيل زيارات بأرقام وثائقها، بلا رؤوس</summary>
        Task<Dictionary<int, SupervisionVisitDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
        /// <summary>تفاصيل تقارير لجان الجودة بأرقام وثائقها، بلا رؤوس ولا قوائم</summary>
        Task<Dictionary<int, SupervisionQualityReportDto>> GetQualityDtosAsync(IReadOnlyCollection<int> ids);
        Task<List<SupervisionVisitCheckDto>> GetChecksAsync(int documentId);
        /// <summary>آخر زيارة منفّذة للعقد قبل هذا الوقت</summary>
        Task<DateTime?> GetPreviousAsync(int contractId, int exceptId, DateTime before);

        /// <summary>يضيف وثيقة بكشفها وما فتحته من ملاحظات، وما تابعته منها، في حفظ واحد</summary>
        Task AddAsync(SupervisionDocument document, IReadOnlyCollection<SupervisionFinding> added);
        /// <summary>يحفظ الزيارة المتتبَّعة وكل ما تغيّر معها (الملاحظات ومتابعاتها) في حفظ واحد</summary>
        Task SaveAsync(SupervisionDocument document, IReadOnlyCollection<SupervisionFinding> added, IReadOnlyCollection<SupervisionFinding> removed, byte[]? expectedRowVersion);
        /// <summary>يحذف الزيارة وفحوصها والملاحظات التي فُتحت فيها (متابعاتها لغيرها تُرفع من ملاحظاتها قبله)</summary>
        Task DeleteAsync(SupervisionDocument document, IReadOnlyCollection<SupervisionFinding> opened);

        // التنبيه الدوري
        Task<List<SupervisionVisitDueRow>> GetResultsDueRowsAsync();
        /// <param name="until">موعد الزيارة التالية حتى هذا اليوم</param>
        Task<List<SupervisionNextVisitRow>> GetNextVisitRowsAsync(DateTime until);
        Task MarkResultsRemindedAsync(int documentId, DateTime at);
        Task MarkNextVisitRemindedAsync(int documentId, DateTime at);
    }
}
