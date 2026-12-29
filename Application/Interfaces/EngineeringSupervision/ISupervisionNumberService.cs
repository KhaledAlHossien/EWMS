using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عدّاد الترقيم: الرقم التالي لنوع وثيقة (أو لعمليات التعاقد) في سنة، داخل معاملة بقفل السطر فلا يتكرر رقم</summary>
    public interface ISupervisionNumberService
    {
        Task<int> NextAsync(SupervisionDocumentKind kind, int year);
        Task<int> NextTenderAsync(int year);
    }
}
