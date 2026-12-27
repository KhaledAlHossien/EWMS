using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.ImportLines
{
    /// <summary>كميات الملف تحل محل بنود المحضر كلها. DryRun: معاينة بلا حفظ</summary>
    public record ImportSupervisionQuantityLinesCommand(int Id, Stream File, bool DryRun) : IRequest<SupervisionItemsImportReportDto>;
}
