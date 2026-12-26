using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.Reports;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Reports;
using Domain.Enums.Reports;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Queries.Export
{
    /// <summary>يُسجَّل في سجل التقارير، ككل ملف يخرج من النظام</summary>
    public class ExportSupervisionBoqQueryHandler : IRequestHandler<ExportSupervisionBoqQuery, SupervisionFileDto>
    {
        private readonly ISupervisionItemsSpreadsheet _spreadsheet;
        private readonly IReportLogService _reportLog;
        private readonly SupervisionBoqSupport _support;
        private readonly SupervisionKit _kit;

        public ExportSupervisionBoqQueryHandler(ISupervisionItemsSpreadsheet spreadsheet, IReportLogService reportLog, SupervisionBoqSupport support, SupervisionKit kit)
        {
            _spreadsheet = spreadsheet;
            _reportLog = reportLog;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionFileDto> Handle(ExportSupervisionBoqQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var boq = await _support.LoadAsync(request.Id, viewer);
            var dto = await _support.DetailAsync(boq, viewer);
            var withPrices = !request.ForPricing && !dto.PricesHidden;
            var title = $"جدول الكميات V{dto.VersionNumber} — {boq.Project.Code} — {boq.Project.Name}";
            var content = _spreadsheet.Export(title, dto.Items, withPrices);
            await _reportLog.AddAsync(ReportRules.Log(viewer, "supervision-boq", title, ReportFormat.Excel,
                withPrices ? $"بالأسعار التقديرية ({dto.CurrencyName})" : "بلا أسعار", dto.Items.Count));
            return SupervisionFileDto.Excel($"BOQ {boq.Project.Code} V{dto.VersionNumber}.xlsx", content);
        }
    }
}
