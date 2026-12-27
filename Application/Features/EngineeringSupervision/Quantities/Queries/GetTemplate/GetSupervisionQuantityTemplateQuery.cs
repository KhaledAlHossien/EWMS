using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetTemplate
{
    /// <summary>قالب كميات محضر ببنود عقده وما كُتب فيه</summary>
    public record GetSupervisionQuantityTemplateQuery(int Id) : IRequest<SupervisionFileDto>;
}
