namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>محضر جلسة فض: مرحلته هي التي تعمل فيها العملية الآن. نتائج العروض تُكتب على العروض لا هنا</summary>
    public class SupervisionTenderSessionFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>عند الإضافة فقط</summary>
        public int TenderId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        /// <summary>ملخص الجلسة؛ يلزم حين لا تقرّ اللجنة ببند، وحين توصي بإعلان الفشل</summary>
        public string? Summary { get; set; }
        /// <summary>قرار تشكيل لجنتها (60 للوثائق والفني، 61 للمالي). null عند الإضافة = آخر قرار سارٍ يوم الجلسة، وعند التعديل = بلا تغيير</summary>
        public int? CommitteeDocumentId { get; set; }
        /// <summary>وقت انعقادها بالساعة</summary>
        public DateTime HeldAt { get; set; }
        public string? Place { get; set; }
        /// <summary>المراقب من خارج اللجنة</summary>
        public string? ObserverName { get; set; }
        /// <summary>إقرارات اللجنة: عدد المغلفات مطابق للسجل، ولا محروم بين العارضين، ولا قرابة</summary>
        public bool CountMatches { get; set; }
        public bool NoBanned { get; set; }
        public bool NoKinship { get; set; }
        /// <summary>للمالية: العرض الموصى بالترسية عليه؛ فارغ = توصي بإعلان الفشل</summary>
        public int? RecommendedBidId { get; set; }
        /// <summary>للمالية: true بالإجماع، false بالأغلبية</summary>
        public bool? IsUnanimous { get; set; }
        /// <summary>إقرارا المالية: فُضّت العروض بالتسلسل وأشّر عليها رئيس اللجنة، وتحققت من نتائجها الحسابية. null = لم تُسأل اللجنة</summary>
        public bool? OpenedInOrder { get; set; }
        public bool? PricesVerified { get; set; }
        /// <summary>أعضاء متممون لهذه الجلسة وحدها (role = 4)؛ null = بلا تغيير</summary>
        public List<SupervisionCommitteeMemberFormDto>? Members { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
