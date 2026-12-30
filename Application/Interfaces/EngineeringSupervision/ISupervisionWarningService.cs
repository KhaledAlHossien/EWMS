using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>إنذارات المقاولين (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionWarningService
    {
        /// <summary>بأرقام وثائقها، بلا رؤوس</summary>
        Task<Dictionary<int, SupervisionWarningDto>> GetDtosAsync(IReadOnlyCollection<int> ids);

        /// <summary>إنذارات العقد غير الملغاة</summary>
        Task<List<SupervisionContractWarningRow>> GetForContractAsync(int contractId);

        /// <summary>كفالات العقد المحجوزة التي انتهت ولم تُمدَّد</summary>
        Task<List<string>> GetExpiredGuaranteesAsync(int contractId, DateTime today);

        /// <summary>الإنذارات المعتمدة على هؤلاء المقاولين في كل الأفرع</summary>
        Task<List<SupervisionContractorWarningRow>> GetForContractorsAsync(IReadOnlyCollection<int> contractorIds);

        /// <summary>إنذارات انتهت مهلتها قبل اليوم ولم يُنبَّه إليها</summary>
        Task<List<SupervisionWarningDeadlineRow>> GetOverdueRowsAsync(DateTime today);

        Task MarkDeadlineNotifiedAsync(int documentId, DateTime at);

        /// <summary>مهل الإنذارات المعتمدة بين يومين</summary>
        Task<List<SupervisionWarningDeadlineRow>> GetDeadlinesAsync(int? branchId, DateTime from, DateTime to);
    }
}
