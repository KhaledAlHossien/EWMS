using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>عدّاد ترقيم الوثائق: آخر رقم صدر لكل نوع وسنة (يُقرأ ويُزاد داخل معاملة بقفل السطر)</summary>
    public class SupervisionNumberSequence
    {
        public SupervisionDocumentKind DocumentKind { get; set; }
        public int Year { get; set; }
        public int LastNumber { get; set; }
    }
}
