using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.ImportPrices
{
    /// <summary>الأسعار الإفرادية لكل البنود المطروحة من Excel، كاملة أو لا شيء. كمية الملف لا تُؤخذ: المطروح هو ما في العملية</summary>
    public class ImportSupervisionBidPricesCommandHandler : IRequestHandler<ImportSupervisionBidPricesCommand, SupervisionItemsImportReportDto>
    {
        private readonly ISupervisionBidService _service;
        private readonly ISupervisionItemsSpreadsheet _spreadsheet;
        private readonly SupervisionBidSupport _support;
        private readonly ISupervisionRetry _retry;
        private readonly SupervisionKit _kit;

        public ImportSupervisionBidPricesCommandHandler(ISupervisionBidService service, ISupervisionItemsSpreadsheet spreadsheet, SupervisionBidSupport support,
            ISupervisionRetry retry, SupervisionKit kit)
        {
            _service = service;
            _spreadsheet = spreadsheet;
            _support = support;
            _retry = retry;
            _kit = kit;
        }

        public Task<SupervisionItemsImportReportDto> Handle(ImportSupervisionBidPricesCommand request, CancellationToken ct)
        {
            // يُقرأ الملف مرة واحدة: مجراه لا يُعاد
            List<SupervisionItemRow>? rows = null;
            return _retry.RunAsync(() => ImportAsync(request, () => rows ??= _spreadsheet.Read(request.File, SupervisionItemRules.MaxItems)), ct);
        }

        private async Task<SupervisionItemsImportReportDto> ImportAsync(ImportSupervisionBidPricesCommand request, Func<List<SupervisionItemRow>> rows)
        {
            var viewer = await _kit.ViewerAsync();
            var bid = await _support.LoadInPhaseAsync(request.Id, SupervisionTenderPhase.Financial, "تُدخل الأسعار", viewer);
            await _service.LoadPricesAsync(bid);
            var items = bid.Tender.Items;
            if (items.Count == 0) throw new InvalidOperationException("لا بنود مطروحة في هذه العملية — اكتب السعر الإجمالي للعرض");

            var (report, prices) = Read(rows(), items);
            report.DryRun = request.DryRun;
            if (request.DryRun) return report;

            SupervisionItemRules.EnsureNoBadRows(report);
            // سعر كان مجموع بنوده يتبعها؛ وسعر إجمالي كُتب من العرض يبقى كما كُتب (ينبَّه على الفرق)
            var follows = bid.Price == null || bid.Price == SupervisionBidSupport.ItemsTotal(bid);
            SupervisionBidSupport.ApplyPrices(bid, prices);
            if (follows) bid.Price = SupervisionBidSupport.ItemsTotal(bid);
            if (bid.Price == 0) throw new InvalidOperationException("مجموع الأسعار في الملف صفر");
            await _support.SaveAsync(bid, null, viewer, SupervisionLogAction.Imported, "استورد أسعار", $"البنود: {prices.Count}\nالمجموع: {SupervisionChanges.Number(report.Amount)}");
            return report;
        }

        private static (SupervisionItemsImportReportDto Report, List<SupervisionBidPriceItemFormDto> Prices) Read(List<SupervisionItemRow> rows, List<SupervisionTenderItem> items)
        {
            var report = new SupervisionItemsImportReportDto { Total = rows.Count };
            var byId = items.ToDictionary(i => i.BoqItemId);
            var matcher = new SupervisionItemMatcher(items.Select(i => new SupervisionContractItemDto
            {
                Id = i.BoqItemId,
                Code = i.BoqItem.Code,
                Description = i.BoqItem.Description,
                Unit = i.BoqItem.Unit
            }).ToList(), "البنود المطروحة");
            var validator = new SupervisionBidPriceItemValidator();
            var prices = new Dictionary<int, SupervisionBidPriceItemFormDto>();
            foreach (var row in rows)
            {
                List<string> errors = [], warnings = [];
                var match = matcher.Match(string.Empty, row.Code, row.Description, row.Unit, errors, warnings);
                var price = SupervisionItemRules.ReadPrice(row.UnitPrice, errors, warnings);
                if (string.IsNullOrWhiteSpace(row.UnitPrice)) errors.Add("السعر الإفرادي مطلوب (اكتب 0 إن كان البند بلا مقابل)");
                if (match != null)
                {
                    var item = new SupervisionBidPriceItemFormDto { BoqItemId = match.Id, UnitPrice = price ?? 0 };
                    errors.AddRange(validator.Validate(item).Errors.Select(e => e.ErrorMessage));
                    if (SupervisionItemRules.TryNumber(row.Quantity, out var quantity) && quantity != byId[match.Id].Quantity)
                        warnings.Add($"الكمية في الملف {SupervisionChanges.Number(quantity)} والمطروح {SupervisionChanges.Number(byId[match.Id].Quantity)}");
                    if (errors.Count == 0) prices[match.Id] = item;
                }
                report.Rows.Add(new SupervisionItemsImportRowDto
                {
                    Row = row.Row,
                    Code = row.Code,
                    Description = SupervisionItemRules.Short(match?.Description ?? row.Description, 150),
                    Ok = errors.Count == 0,
                    Message = string.Join(" — ", errors.Count > 0 ? errors : warnings)
                });
            }
            report.Valid = prices.Count;
            report.Amount = prices.Values.Sum(p => SupervisionRules.LineTotal(byId[p.BoqItemId].Quantity, p.UnitPrice));
            // بند مطروح غاب عن الملف: سطر خطأ بلا رقم، إلا إن ورد وفيه خطأ آخر
            var seen = report.Rows.Where(r => !r.Ok).Select(r => r.Code.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var missing in items.Where(i => !prices.ContainsKey(i.BoqItemId) && !seen.Contains(i.BoqItem.Code)).OrderBy(i => i.BoqItem.SortOrder))
                report.Rows.Add(new SupervisionItemsImportRowDto
                {
                    Code = missing.BoqItem.Code,
                    Description = SupervisionItemRules.Short(missing.BoqItem.Description, 150),
                    Message = "بند مطروح غير موجود في الملف — تُسعَّر البنود كلها"
                });
            return (report, prices.Values.ToList());
        }
    }
}
