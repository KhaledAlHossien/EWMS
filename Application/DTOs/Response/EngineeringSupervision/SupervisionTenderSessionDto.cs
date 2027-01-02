namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>محضر جلسة فض: رأس الوثيقة (وفي members لجنتها من قرار تشكيلها ومعها المتممون) وجدول نتائج عروضها</summary>
    public class SupervisionTenderSessionDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        public int Phase { get; set; }
        public string PhaseName { get; set; } = string.Empty;
        /// <summary>عملة العملية: أسعار عروض المحضر وتأميناتها</summary>
        public int Currency { get; set; }
        public string CurrencyName { get; set; } = string.Empty;

        /// <summary>قرار تشكيل اللجنة (رقم ورقته وإلا رقم النظام) ومدته</summary>
        public int CommitteeDocumentId { get; set; }
        public string CommitteeNumber { get; set; } = string.Empty;
        public DateTime CommitteeDate { get; set; }
        public DateTime? CommitteeValidUntil { get; set; }
        public int CommitteeStatus { get; set; }
        public string CommitteeStatusName { get; set; } = string.Empty;

        public DateTime HeldAt { get; set; }
        public string? Place { get; set; }
        public string? ObserverName { get; set; }
        public bool CountMatches { get; set; }
        public bool NoBanned { get; set; }
        public bool NoKinship { get; set; }

        /// <summary>للمالية: الموصى به؛ فارغ = توصي بإعلان الفشل</summary>
        public int? RecommendedBidId { get; set; }
        public string? RecommendedName { get; set; }
        public bool? IsUnanimous { get; set; }
        /// <summary>إقرارا المالية؛ null = لم تُسأل اللجنة (محضر أقدم، أو جلسة غير مالية) فلا يُطبع شيء عنهما</summary>
        public bool? OpenedInOrder { get; set; }
        public bool? PricesVerified { get; set; }

        /// <summary>العروض ونتائجها في هذه المرحلة، في التفاصيل فقط. لمحضر مؤرشف: كما كانت يوم اعتماده، لا كما صارت بعده</summary>
        public List<SupervisionBidDto> Bids { get; set; } = [];
    }
}
