using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>محاضر جلسات الفض (رؤوسها في ISupervisionDocumentService)</summary>
    public interface ISupervisionTenderSessionService
    {
        Task<Dictionary<int, SupervisionTenderSessionDto>> GetDtosAsync(IReadOnlyCollection<int> ids);
        /// <summary>جدول العروض المثبَّت لمحضر مؤرشف</summary>
        Task<List<SupervisionTenderSessionResult>> GetResultsAsync(int documentId);
        /// <summary>عاد المحضر مسودة: يُمحى جدوله المثبَّت مع حفظه</summary>
        Task ClearResultsAsync(int documentId);
        /// <summary>آخر قرار تشكيل من هذا النوع في الفرع يسري في هذا اليوم: المؤرشف أولاً، ثم ما ينتظر التوقيع أو المسودة</summary>
        Task<int?> FindCommitteeAsync(int branchId, SupervisionDocumentKind kind, DateTime day);
        /// <summary>قرار تشكيل غير ملغى من هذا النوع في الفرع، متتبَّع بأعضائه</summary>
        Task<SupervisionDocument?> GetCommitteeAsync(int documentId, int branchId, SupervisionDocumentKind kind);
        /// <summary>أعضاء لجان جلسات العملية الأخرى التي قرار لجنتها من هذا النوع، ومعهم متمموها</summary>
        Task<List<SupervisionCommitteeMember>> GetMembersAsync(int tenderId, SupervisionDocumentKind committee, int exceptDocumentId);
    }
}
