using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>تفاصيل محاضر حصر الكميات (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionQuantityService
    {
        /// <summary>متتبَّع بسطوره</summary>
        Task<SupervisionQuantityReport?> GetWithLinesAsync(int documentId);
        /// <summary>محاضر العقد المؤرشفة متتبَّعة بسطورها، لإعادة حساب المتراكم فيها</summary>
        Task<List<SupervisionQuantityReport>> GetArchivedAsync(int contractId);

        /// <summary>تفاصيل محاضر بأرقامها، بلا رؤوس ولا سطور</summary>
        Task<Dictionary<int, SupervisionQuantityReportDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
        /// <summary>سطور محضر بترتيب بنود العقد</summary>
        Task<List<SupervisionQuantityLineDto>> GetLinesAsync(int documentId);
        /// <summary>سطور كل المحاضر المؤرشفة للعقد (قراءة فقط)</summary>
        Task<List<SupervisionMeasuredRow>> GetMeasuredAsync(int contractId);
        /// <summary>فترات المحاضر المؤرشفة للعقد من الأقدم</summary>
        Task<List<SupervisionReportPeriodRow>> GetPeriodsAsync(int contractId);
        /// <summary>أرقام تقارير مطابقة المواد التي تذكر المحضر</summary>
        Task<List<string>> GetMaterialReportsAsync(int documentId);
    }
}
