using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Commands.ImportLines
{
    public record ImportSupervisionPriceMatchLinesCommand(int Id, Stream File, bool DryRun) : IRequest<SupervisionItemsImportReportDto>;
}
