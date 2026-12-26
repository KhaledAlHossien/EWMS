using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByProject
{
    public record GetSupervisionProjectLogQuery(int ProjectId, int Page, int PageSize) : IRequest<PagedResultDto<SupervisionActivityLogDto>>;
}
