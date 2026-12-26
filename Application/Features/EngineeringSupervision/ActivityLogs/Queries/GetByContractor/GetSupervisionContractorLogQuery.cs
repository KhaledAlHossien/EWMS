using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByContractor
{
    public record GetSupervisionContractorLogQuery(int ContractorId, int Page, int PageSize) : IRequest<PagedResultDto<SupervisionActivityLogDto>>;
}
