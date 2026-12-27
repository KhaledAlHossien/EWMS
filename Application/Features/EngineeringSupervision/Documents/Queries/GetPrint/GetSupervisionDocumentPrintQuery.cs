using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Queries.GetPrint
{
    public record GetSupervisionDocumentPrintQuery(int Id) : IRequest<SupervisionDocumentPrintDto>;
}
