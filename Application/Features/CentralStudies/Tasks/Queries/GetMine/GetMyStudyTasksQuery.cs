using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using MediatR;

namespace Application.Features.CentralStudies.Tasks.Queries.GetMine
{
    public record GetMyStudyTasksQuery(bool OpenOnly, int Page, int PageSize) : IRequest<PagedResultDto<StageTaskDto>>;
}
