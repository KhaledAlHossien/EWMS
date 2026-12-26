using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Queries.GetTemplate
{
    /// <summary>قالب Excel واحد لجدول الكميات ولبنود العقد</summary>
    public record GetSupervisionItemsTemplateQuery : IRequest<SupervisionFileDto>;
}
