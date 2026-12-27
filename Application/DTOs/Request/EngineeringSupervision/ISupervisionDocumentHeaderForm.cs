namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>ما يُكتب على كل وثيقة مهما كان نوعها: فحصه وتطبيقه واحد</summary>
    public interface ISupervisionDocumentHeaderForm
    {
        string? PaperNumber { get; }
        DateTime DocumentDate { get; }
        string? Summary { get; }
    }
}
