using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>المستند الرسمي في سلسلة ما قبل المشروع: حالة + منشئ + توقيت + منع الحفظ المتزامن</summary>
    public interface IStudyDocument
    {
        int Id { get; }
        StudyDocumentStatus Status { get; set; }
        int CreatedByUserId { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime? UpdatedAt { get; set; }
    }
}
