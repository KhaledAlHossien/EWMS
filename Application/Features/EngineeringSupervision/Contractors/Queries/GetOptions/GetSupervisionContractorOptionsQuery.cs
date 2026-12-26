using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Queries.GetOptions
{
    /// <summary>قائمة اختيار المقاول في نموذج العقد: أول 50 بالاسم أو بنص البحث، بلا بياناته الشخصية</summary>
    public record GetSupervisionContractorOptionsQuery(string? Search) : IRequest<List<SupervisionContractorBriefDto>>;
}
