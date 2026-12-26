using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Queries.GetAll
{
    public record GetSupervisionContractsQuery(SupervisionContractFilterDto Filter) : IRequest<PagedResultDto<SupervisionContractDto>>;
}
