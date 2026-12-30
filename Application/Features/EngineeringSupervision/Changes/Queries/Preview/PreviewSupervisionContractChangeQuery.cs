using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Queries.Preview
{
    /// <summary>أثر الأمر على العقد أثناء تعبئة النموذج، بلا حفظ</summary>
    public record PreviewSupervisionContractChangeQuery(SupervisionContractChangeFormDto Dto) : IRequest<SupervisionChangePreviewDto>;
}
