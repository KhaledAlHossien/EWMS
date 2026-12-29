namespace Application.Features.EngineeringSupervision.Dashboards
{
    /// <summary>من تنتظره المعاملة: شخص بعينه (UserId)، أو كل من يملك Permission في الفرع</summary>
    /// <param name="Capacity">صفته حين يوقّع: «رئيس الفرع»، «عضو اللجنة»</param>
    public sealed record SupervisionWaitingParty(string? Permission, int? UserId = null, string? UserName = null, string? Capacity = null);
}
