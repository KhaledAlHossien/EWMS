using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Commands.ImportLines
{
    /// <summary>مواد الملف تحل محل مواد التقرير كلها. DryRun: معاينة بلا حفظ</summary>
    public record ImportSupervisionMaterialLinesCommand(int Id, Stream File, bool DryRun) : IRequest<SupervisionItemsImportReportDto>;
}
