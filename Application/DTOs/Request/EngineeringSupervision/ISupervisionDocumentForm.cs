namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>ما يُكتب على كل وثيقة مهما كان نوعها (الوثائق العامة ومحضر الحصر ومطابقة المواد): فحصه وتطبيقه واحد</summary>
    public interface ISupervisionDocumentForm
    {
        /// <summary>1 من الإدارة، 2 وارد من الفرع التنفيذي</summary>
        int Source { get; }
        string? PaperNumber { get; }
        DateTime DocumentDate { get; }
        string? Summary { get; }
        List<SupervisionPersonFormDto>? People { get; }
    }
}
