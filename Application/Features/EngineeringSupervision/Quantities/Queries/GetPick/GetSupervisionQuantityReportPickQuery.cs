using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetPick
{
    public record GetSupervisionQuantityReportPickQuery(int ContractId) : IRequest<List<SupervisionDocumentPickDto>>;
}
