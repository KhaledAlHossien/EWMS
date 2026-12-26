using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.ImportItems
{
    /// <summary>بنود الملف تحل محل بنود العقد كلها. DryRun: معاينة بلا حفظ</summary>
    public record ImportSupervisionContractItemsCommand(int Id, Stream File, bool DryRun) : IRequest<SupervisionItemsImportReportDto>;
}
