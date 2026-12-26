using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Queries.Export
{
    /// <summary>ForPricing: عمود السعر فارغ ليملأه المقاول، ثم يُستورد الملف إلى العقد كما هو</summary>
    public record ExportSupervisionBoqQuery(int Id, bool ForPricing) : IRequest<SupervisionFileDto>;
}
