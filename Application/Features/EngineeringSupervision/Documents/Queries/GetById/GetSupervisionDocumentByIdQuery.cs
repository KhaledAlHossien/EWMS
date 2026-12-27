using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Queries.GetById
{
    public record GetSupervisionDocumentByIdQuery(int Id) : IRequest<SupervisionDocumentDto>;
}
