using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.PriceMatches
{
    /// <summary>بند في المطابقة: كميته في الكشوف كما كُتبت، والمعتمدة وسعرها كما هما الآن</summary>
    public sealed record SupervisionPriceMatchRow(SupervisionContractItemDto Item, decimal Statements, decimal Approved, string? Note);
}
