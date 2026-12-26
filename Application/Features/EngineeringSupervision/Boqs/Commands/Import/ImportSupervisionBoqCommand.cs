using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Commands.Import
{
    /// <summary>DryRun: معاينة بلا حفظ. الحفظ للملف كاملاً أو لا شيء</summary>
    public record ImportSupervisionBoqCommand(int ProjectId, int Currency, Stream File, string? FileName, bool DryRun) : IRequest<SupervisionItemsImportReportDto>;
}
