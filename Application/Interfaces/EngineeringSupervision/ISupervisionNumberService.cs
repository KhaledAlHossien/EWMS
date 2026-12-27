using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عدّاد ترقيم الوثائق: الرقم التالي لنوع وسنة، داخل معاملة بقفل السطر فلا يتكرر رقم</summary>
    public interface ISupervisionNumberService
    {
        Task<int> NextAsync(SupervisionDocumentKind kind, int year);
    }
}
