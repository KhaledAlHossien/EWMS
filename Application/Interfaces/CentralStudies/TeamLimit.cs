namespace Application.Interfaces.CentralStudies
{
    /// <summary>حدّ الفريق الذي يراه المستخدم: صف قسمه، وأعضاء مكتبه فقط أو هو وحده (ProjectScope.TeamLimit)</summary>
    public sealed record TeamLimit(int DepartmentId, int? OfficeId, int? OnlyUserId);
}
