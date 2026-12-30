namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// ما تُحسب منه مؤشرات التعاقد: أسطر قليلة الحقول لما وقع بين بداية الفترة السابقة ونهاية المطلوبة، وتقسيمها على الفترتين في الذاكرة
    /// (SupervisionIndicatorRules)
    /// </summary>
    public interface ISupervisionIndicatorService
    {
        /// <summary>أُعلنت أو أُعيد طرحها أو فشلت أو أُلغيت في المدى</summary>
        Task<List<SupervisionTenderIndicatorRow>> GetTendersAsync(SupervisionIndicatorScope scope);
        Task<List<SupervisionBidIndicatorRow>> GetBidsAsync(SupervisionIndicatorScope scope);
        /// <summary>كتب الترسية المؤرشفة بتواريخها</summary>
        Task<List<SupervisionAwardIndicatorRow>> GetAwardsAsync(SupervisionIndicatorScope scope);
        /// <summary>وُقّعت أو صُدّقت أو بُوشرت أو فُسخت أو أُلغيت في المدى</summary>
        /// <param name="withEstimates">الكلفة التقديرية لعملياتها (بصلاحيتها)</param>
        /// <param name="withSecrets">السعر السري لعملياتها (بصلاحيته)</param>
        Task<List<SupervisionContractIndicatorRow>> GetContractsAsync(SupervisionIndicatorScope scope, bool withEstimates, bool withSecrets);
        Task<List<SupervisionGuaranteeIndicatorRow>> GetGuaranteeDecisionsAsync(SupervisionIndicatorScope scope);
        /// <summary>المحجوز الآن بنوعه وعملته، وما ينتهي منه حتى <paramref name="expiringUntil"/></summary>
        Task<List<SupervisionHeldTotalRow>> GetHeldGuaranteesAsync(SupervisionIndicatorScope scope, DateTime expiringUntil);
        Task<List<SupervisionPenaltyIndicatorRow>> GetPenaltiesAsync(SupervisionIndicatorScope scope);
        /// <summary>أوامر التغيير المعتمدة بتاريخ الأمر</summary>
        Task<List<SupervisionChangeIndicatorRow>> GetChangesAsync(SupervisionIndicatorScope scope);
        /// <summary>إنذارات المقاولين المعتمدة بتاريخ الإنذار</summary>
        Task<List<SupervisionWarningIndicatorRow>> GetWarningsAsync(SupervisionIndicatorScope scope);
        /// <summary>عقود الحد القائمة التي غيّرت الأوامر قيمتها (الآن، لا في المدى)</summary>
        Task<List<SupervisionChangeLimitRow>> GetChangedContractsAsync(SupervisionIndicatorScope scope);
        /// <summary>الوثائق المؤرشفة بنوعها ومصدرها، قبل <paramref name="split"/> وبعده</summary>
        Task<List<SupervisionDocumentCountRow>> GetDocumentsAsync(SupervisionIndicatorScope scope, DateTime split);
        /// <summary>قُدّمت أو بُتّ فيها في المدى، أو ما زالت قيد الدراسة</summary>
        Task<List<SupervisionComplaintIndicatorRow>> GetComplaintsAsync(SupervisionIndicatorScope scope);
        /// <summary>كم وثيقة أُرسلت للتوقيع بين التاريخين، وكم منها رُفضت فيهما فعادت إلى من أعدّها</summary>
        Task<SupervisionReturnsRow> GetReturnsAsync(SupervisionIndicatorScope scope, DateTime from, DateTime until);
        /// <summary>سجل المقاولين المشترك بحالته واختصاصه</summary>
        Task<List<SupervisionContractorCountRow>> GetContractorsAsync();
        Task<List<DateTime>> GetNewContractorsAsync(DateTime from, DateTime until);
    }
}
