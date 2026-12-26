using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Queries.GetAll
{
    public record GetSupervisionContractorsQuery(SupervisionContractorFilterDto Filter) : IRequest<PagedResultDto<SupervisionContractorDto>>;
}
