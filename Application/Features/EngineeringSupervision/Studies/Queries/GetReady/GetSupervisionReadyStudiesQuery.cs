using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetReady
{
    /// <summary>«جاهز للتنفيذ»: الدراسات المسلَّمة التي لم يُفتح لها مشروع إشراف</summary>
    public record GetSupervisionReadyStudiesQuery(SupervisionReadyStudyFilterDto Filter) : IRequest<PagedResultDto<SupervisionReadyStudyDto>>;
}
