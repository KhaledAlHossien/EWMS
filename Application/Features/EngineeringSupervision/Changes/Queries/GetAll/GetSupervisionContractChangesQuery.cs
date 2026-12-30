using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Queries.GetAll
{
    public record GetSupervisionContractChangesQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionContractChangeDto>>;
}
