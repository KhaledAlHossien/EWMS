using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.ImportPrices
{
    /// <summary>ملف بنود العملية بعد أن ملأ العارض أسعاره. DryRun: معاينة بلا حفظ</summary>
    public record ImportSupervisionBidPricesCommand(int Id, Stream File, bool DryRun) : IRequest<SupervisionItemsImportReportDto>;
}
