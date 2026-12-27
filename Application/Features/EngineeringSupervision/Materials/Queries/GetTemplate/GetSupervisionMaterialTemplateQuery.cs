using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Queries.GetTemplate
{
    /// <summary>قالب مواد تقرير بما كُتب فيه، أو بسطر مثال</summary>
    public record GetSupervisionMaterialTemplateQuery(int Id) : IRequest<SupervisionFileDto>;
}
