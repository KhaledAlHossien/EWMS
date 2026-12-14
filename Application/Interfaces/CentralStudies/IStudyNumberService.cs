using Domain.Enums.CentralStudiesBranch;

namespace Application.Interfaces.CentralStudies
{
    /// <summary>عدّاد ترقيم المستندات: الرقم التالي لنوع وسنة، داخل معاملة بقفل السطر فلا يتكرر رقم</summary>
    public interface IStudyNumberService
    {
        Task<int> NextAsync(StudyDocumentType type, int year);
    }
}
