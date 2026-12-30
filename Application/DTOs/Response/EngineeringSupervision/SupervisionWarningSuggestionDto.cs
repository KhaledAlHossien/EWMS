namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>إنذار يقترحه النظام على صفحة العقد، والقرار لمن يملك إضافته</summary>
    /// <param name="Reason">المخالفة التي يُفتح بها النموذج</param>
    /// <param name="Why">ما اقتُرح لأجله</param>
    public sealed record SupervisionWarningSuggestionDto(int Reason, string ReasonName, string Why);
}
