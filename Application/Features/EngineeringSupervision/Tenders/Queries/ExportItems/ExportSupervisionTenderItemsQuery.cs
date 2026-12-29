using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Queries.ExportItems
{
    /// <summary>البنود المطروحة بكمياتها وعمود سعر فارغ: يملؤه العارض، ويُستورد كما هو إلى عرضه</summary>
    public record ExportSupervisionTenderItemsQuery(int Id) : IRequest<SupervisionFileDto>;
}
