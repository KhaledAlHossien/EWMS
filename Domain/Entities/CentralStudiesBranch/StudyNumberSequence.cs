using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>عدّاد الترقيم: آخر رقم صدر لكل نوع مستند وسنة (يُقرأ ويُزاد داخل معاملة بقفل السطر)</summary>
    public class StudyNumberSequence
    {
        public StudyDocumentType DocumentType { get; set; }
        public int Year { get; set; }
        public int LastNumber { get; set; }
    }
}
