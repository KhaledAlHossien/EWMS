using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Queries.GetTemplate
{
    /// <summary>ملف Excel ببنود العقد كلها وكمياتها المعتمدة، ليُملأ بكميات الكشوف ويُستورد في المطابقة</summary>
    public record GetSupervisionPriceMatchTemplateQuery(int Id) : IRequest<SupervisionFileDto>;
}
