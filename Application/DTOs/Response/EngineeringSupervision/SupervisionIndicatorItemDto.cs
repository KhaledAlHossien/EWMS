namespace Application.DTOs.Response.EngineeringSupervision
{
    public sealed record SupervisionIndicatorItemDto(string Label, decimal Value, decimal? Previous);
}
