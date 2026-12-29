namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>من تنتظره المعاملة؛ والصفة للموقّعين: «رئيس الفرع»، «عضو اللجنة»</summary>
    public sealed record SupervisionResponsibleDto(int UserId, string Name, string? Capacity);
}
