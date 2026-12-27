using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Queries.GetAll
{
    public record GetSupervisionDocumentsQuery(SupervisionDocumentFilterDto Filter) : IRequest<PagedResultDto<SupervisionDocumentDto>>;
}
