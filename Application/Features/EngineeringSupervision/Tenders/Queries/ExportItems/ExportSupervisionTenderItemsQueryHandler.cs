using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.Reports;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Reports;
using Domain.Enums.Reports;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Queries.ExportItems
{
    /// <summary>يُسجَّل في سجل التقارير، ككل ملف يخرج من النظام</summary>
    public class ExportSupervisionTenderItemsQueryHandler : IRequestHandler<ExportSupervisionTenderItemsQuery, SupervisionFileDto>
    {
        private readonly ISupervisionTenderService _service;
        private readonly ISupervisionItemsSpreadsheet _spreadsheet;
        private readonly IReportLogService _reportLog;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public ExportSupervisionTenderItemsQueryHandler(ISupervisionTenderService service, ISupervisionItemsSpreadsheet spreadsheet, IReportLogService reportLog,
            SupervisionTenderSupport support, SupervisionKit kit)
        {
            _service = service;
            _spreadsheet = spreadsheet;
            _reportLog = reportLog;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionFileDto> Handle(ExportSupervisionTenderItemsQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadAsync(request.Id, viewer);
            var items = (await _service.GetItemsAsync(tender.Id, withEstimates: false))
                .Select(i => new SupervisionBoqItemDto { Code = i.Code, Description = i.Description, Unit = i.Unit, Quantity = i.Quantity }).ToList();
            if (items.Count == 0) throw new InvalidOperationException("لا بنود في هذه العملية — العرض فيها بسعر إجمالي");
            var title = $"بنود عملية التعاقد {SupervisionTenderRules.Label(tender)}";
            var content = _spreadsheet.Export(title, items, withPrices: false);
            await _reportLog.AddAsync(ReportRules.Log(viewer, "supervision-tender", title, ReportFormat.Excel, "بلا أسعار", items.Count));
            return SupervisionFileDto.Excel($"{tender.Number}.xlsx", content);
        }
    }
}
