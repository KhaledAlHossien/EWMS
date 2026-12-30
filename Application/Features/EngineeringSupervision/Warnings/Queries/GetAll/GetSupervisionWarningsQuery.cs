using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Warnings.Queries.GetAll
{
    public record GetSupervisionWarningsQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionWarningDto>>;
}
