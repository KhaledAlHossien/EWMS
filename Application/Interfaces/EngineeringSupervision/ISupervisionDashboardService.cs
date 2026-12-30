namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// ما تُحسب منه لوحة التعاقد: أسطر مسطّحة باستعلام لكل جدول، والحساب في الذاكرة (SupervisionWaitingRules وSupervisionDeadlineRules).
    /// branchId فارغ = كل الفروع. المشاريع المفتوحة وحدها.
    /// </summary>
    public interface ISupervisionDashboardService
    {
        /// <summary>عمليات التعاقد التي لم ينتهِ أمرها</summary>
        Task<List<SupervisionTenderStageRow>> GetOpenTendersAsync(int? branchId, int? projectId);
        /// <summary>محاضرها وكتب ترسيتها وإخطاراتها بكل حالاتها</summary>
        Task<List<SupervisionTenderPaperRow>> GetTenderPapersAsync(int? branchId, int? projectId);
        /// <summary>تظلمات لم يُبتّ فيها: رقم العملية وأقدم تاريخ</summary>
        Task<Dictionary<int, DateTime>> GetPendingComplaintsAsync(int? branchId, int? projectId);
        /// <summary>عقود لم تُباشَر: قيد الإعداد، أو تنتظر التصديق أو المباشرة</summary>
        Task<List<SupervisionContractStageRow>> GetContractsBeforeCommencementAsync(int? branchId, int? projectId);
        /// <summary>وثائق بانتظار التواقيع من أي نوع، عدا وثائق العمليات (تأتي مع عملياتها)</summary>
        Task<List<SupervisionWaitingDocumentRow>> GetPendingDocumentsAsync(int? branchId, int? projectId);
        /// <summary>كل تواقيع الوثائق التي ما زالت بانتظار التواقيع</summary>
        Task<List<SupervisionWaitingSignatureRow>> GetSignaturesAsync(int? branchId, int? projectId);
        /// <summary>آخر قرار مؤرشف لكل لجنة فض في كل فرع</summary>
        Task<List<SupervisionCommitteeValidityRow>> GetOpeningCommitteesAsync(int? branchId);
        /// <summary>كل الكفالات المحجوزة؛ واسما المشروع والمقاول لما ينتهي حتى namedUntil وحده، وهو ما يُعرض سطراً سطراً</summary>
        Task<List<SupervisionHeldGuaranteeRow>> GetHeldGuaranteesAsync(int? branchId, DateTime namedUntil);
        /// <summary>عقود قائمة غيّرت الأوامر قيمتها، وما بلغته من حدها</summary>
        Task<List<SupervisionChangeLimitRow>> GetChangedContractsAsync(int? branchId);
        Task<Dictionary<int, string>> GetBranchNamesAsync(IReadOnlyCollection<int> branchIds);
        /// <summary>الجهات الطالبة المكتوبة في العمليات، لفلتر المؤشرات</summary>
        Task<List<string>> GetRequestingPartiesAsync(int? branchId);
    }
}
