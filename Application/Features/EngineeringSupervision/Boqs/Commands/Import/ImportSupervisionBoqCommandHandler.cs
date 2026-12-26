using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.MapLayers;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Commands.Import
{
    /// <summary>
    /// نسخة جديدة من ملف Excel. يُقبل الملف كاملاً أو لا شيء: جدول كميات ناقص أسوأ من جدول لم يُستورد.
    /// كود مكرر داخل الملف مسموح بتنبيه حتى يصل جدول حقيقي من الفرع يحسم ذلك.
    /// </summary>
    public class ImportSupervisionBoqCommandHandler : IRequestHandler<ImportSupervisionBoqCommand, SupervisionItemsImportReportDto>
    {
        private readonly ISupervisionItemsSpreadsheet _spreadsheet;
        private readonly SupervisionBoqSupport _support;
        private readonly SupervisionKit _kit;

        public ImportSupervisionBoqCommandHandler(ISupervisionItemsSpreadsheet spreadsheet, SupervisionBoqSupport support, SupervisionKit kit)
        {
            _spreadsheet = spreadsheet;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionItemsImportReportDto> Handle(ImportSupervisionBoqCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.OpenProjectAsync(request.ProjectId, viewer);
            var rows = _spreadsheet.Read(request.File, SupervisionItemRules.MaxItems);

            var report = new SupervisionItemsImportReportDto { DryRun = request.DryRun, Total = rows.Count };
            var validator = new SupervisionBoqItemValidator();
            var repeated = rows.Select(r => r.Code.Trim()).Where(c => c.Length > 0).GroupBy(c => c, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var valid = new List<SupervisionBoqItemFormDto>();
            foreach (var row in rows)
            {
                List<string> errors = [], warnings = [];
                var item = new SupervisionBoqItemFormDto
                {
                    Code = row.Code,
                    Section = row.Section,
                    Description = row.Description,
                    Unit = row.Unit,
                    Quantity = SupervisionItemRules.ReadQuantity(row.Quantity, errors, warnings),
                    EstimatedUnitPrice = SupervisionItemRules.ReadPrice(row.UnitPrice, errors, warnings)
                };
                errors.AddRange(validator.Validate(item).Errors.Select(e => e.ErrorMessage));
                if (errors.Count == 0)
                {
                    if (repeated.Contains(row.Code.Trim())) warnings.Add("الكود مكرر في الملف");
                    if (item.Quantity == 0) warnings.Add("الكمية صفر");
                    valid.Add(item);
                }
                report.Rows.Add(new SupervisionItemsImportRowDto
                {
                    Row = row.Row,
                    Code = row.Code,
                    Description = SupervisionItemRules.Short(row.Description, 150),
                    Ok = errors.Count == 0,
                    Message = string.Join(" — ", errors.Count > 0 ? errors : warnings)
                });
            }
            report.Valid = valid.Count;
            if (SupervisionBoqSupport.CanSeePrices(viewer, project) && valid.Any(i => i.EstimatedUnitPrice != null))
                report.Amount = valid.Sum(i => SupervisionRules.LineTotal(i.Quantity, i.EstimatedUnitPrice ?? 0));
            if (request.DryRun) return report;

            var bad = report.Rows.Where(r => !r.Ok).Select(r => r.Row).ToList();
            if (bad.Count > 0)
                throw new InvalidOperationException($"لم يُحفظ شيء: في الملف أخطاء ({SupervisionItemRules.RowsText(bad)}) — راجع المعاينة وصحّحها ثم أعد الاستيراد");
            var boq = await _support.AddVersionAsync(project, viewer, (SupervisionCurrency)request.Currency, MapFileRules.SafeFileName(request.FileName), valid);
            report.BoqId = boq.Id;
            report.VersionNumber = boq.VersionNumber;
            return report;
        }
    }
}
