using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByDocument
{
    public record GetSupervisionDocumentLogQuery(int DocumentId, int Page, int PageSize) : IRequest<PagedResultDto<SupervisionActivityLogDto>>;
}
