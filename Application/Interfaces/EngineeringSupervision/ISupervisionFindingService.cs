using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public interface ISupervisionFindingService
    {
        /// <summary>كل ملاحظات العقد متتبَّعة بمتابعاتها وزياراتها (لحفظ نتائج زيارة أو حذفها)</summary>
        Task<List<SupervisionFinding>> GetForContractAsync(int contractId);
        /// <summary>مراجع ملاحظات تربطها بها فحوص زيارات أخرى (لا تُحذف)</summary>
        Task<List<int>> GetCheckedElsewhereAsync(IReadOnlyCollection<int> findingIds, int exceptDocumentId);

        Task<(List<SupervisionFindingDto> Items, int Total)> SearchAsync(SupervisionFindingFilterDto filter, int? branchLimit, DateTime today, int page, int pageSize);
        Task<SupervisionFindingDto?> GetDtoAsync(int id);
        /// <summary>null = غير موجودة</summary>
        Task<SupervisionFindingOwner?> GetOwnerAsync(int id);
        /// <summary>ملاحظات فُتحت في زيارة</summary>
        Task<List<SupervisionFindingDto>> GetOpenedInAsync(int documentId);
        /// <summary>المفتوحة على العقد بترتيب مراجعها</summary>
        Task<List<SupervisionFindingDto>> GetOpenAsync(int contractId);
        /// <summary>متابعات ملاحظة بترتيب زياراتها</summary>
        Task<List<SupervisionFindingFollowUpDto>> GetFollowUpsAsync(int findingId);
        /// <summary>ما تابعته زيارة</summary>
        Task<List<SupervisionFindingFollowUpDto>> GetFollowUpsOfVisitAsync(int documentId);

        /// <summary>المتأخرة التي لم يُنبَّه عنها في مشاريع مفتوحة (التنبيه الدوري)</summary>
        Task<List<SupervisionOverdueFindingRow>> GetOverdueRowsAsync(DateTime today);
        Task MarkOverdueNotifiedAsync(IReadOnlyCollection<int> ids, DateTime at);
    }
}
