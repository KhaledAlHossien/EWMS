using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Commands.ImportLines
{
    /// <summary>
    /// كميات الكشوف من Excel (البند يُعرف كما في SupervisionItemMatcher). سطر بلا كمية ولا ملاحظة يُتجاوز (القالب فيه بنود العقد
    /// كلها). الملف كاملاً أو لا شيء.
    /// </summary>
    public class ImportSupervisionPriceMatchLinesCommandHandler : IRequestHandler<ImportSupervisionPriceMatchLinesCommand, SupervisionItemsImportReportDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionPriceMatchService _matches;
        private readonly ISupervisionContractService _contracts;
        private readonly ISupervisionPricesSpreadsheet _spreadsheet;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionPriceMatchSupport _support;
        private readonly SupervisionKit _kit;

        public ImportSupervisionPriceMatchLinesCommandHandler(ISupervisionDocumentService service, ISupervisionPriceMatchService matches,
            ISupervisionContractService contracts, ISupervisionPricesSpreadsheet spreadsheet, SupervisionDocumentSupport documents, SupervisionPriceMatchSupport support,
            SupervisionKit kit)
        {
            _service = service;
            _matches = matches;
            _contracts = contracts;
            _spreadsheet = spreadsheet;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionItemsImportReportDto> Handle(ImportSupervisionPriceMatchLinesCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.PriceMatch);
            var items = await _contracts.GetItemsAsync(document.ContractId!.Value);
            var rows = _spreadsheet.Read(request.File, SupervisionItemRules.MaxItems).Where(r => (r.Statements + r.Note).Length > 0).ToList();
            if (rows.Count == 0) throw new InvalidOperationException("لا كميات في الملف — املأ عمود «الكمية الإجمالية في الكشوف» ثم أعد الرفع");

            var approved = (await _support.DetailAsync(document.Id, viewer)).Lines.ToDictionary(l => l.ContractItemId, l => l.ApprovedQuantity);
            var matcher = new SupervisionItemMatcher(items);
            var validator = new SupervisionPriceMatchLineValidator();
            var result = new SupervisionItemsImportReportDto { DryRun = request.DryRun, Total = rows.Count, Amount = 0 };
            var valid = new List<SupervisionPriceMatchLineFormDto>();
            foreach (var row in rows)
            {
                List<string> errors = [], warnings = [];
                var item = matcher.Match(row.ItemId, row.Code, row.Description, row.Unit, errors, warnings);
                var line = new SupervisionPriceMatchLineFormDto
                {
                    ContractItemId = item?.Id ?? 0,
                    StatementsQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Statements, "كمية الكشوف", errors, warnings),
                    Note = row.Note
                };
                if (item != null)
                {
                    if (errors.Count == 0) errors.AddRange(validator.Validate(line).Errors.Select(e => e.ErrorMessage));
                    AddDifference(line.StatementsQuantity ?? 0, approved.GetValueOrDefault(item.Id), warnings);
                }
                if (errors.Count == 0)
                {
                    valid.Add(line);
                    result.Amount += SupervisionRules.LineTotal(line.StatementsQuantity ?? 0, item!.UnitPrice);
                }
                result.Rows.Add(new SupervisionItemsImportRowDto
                {
                    Row = row.Row,
                    Code = item?.Code ?? row.Code,
                    Description = SupervisionItemRules.Short(item?.Description ?? row.Description, 150),
                    Ok = errors.Count == 0,
                    Message = string.Join(" — ", errors.Count > 0 ? errors : warnings)
                });
            }
            result.Valid = valid.Count;
            if (request.DryRun) return result;

            SupervisionItemRules.EnsureNoBadRows(result);
            await _support.ApplyStatementsAsync(document, (await _matches.GetWithLinesAsync(document.Id))!, items, valid);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Imported, "استورد كميات الكشوف إلى",
                $"البنود: {valid.Count}\nقيمتها بأسعار العقد: {SupervisionChanges.Number(result.Amount)}");
            return result;
        }

        private static void AddDifference(decimal statements, decimal approved, List<string> warnings)
        {
            if (statements == approved) return;
            warnings.Add($"المعتمد ميدانياً {SupervisionChanges.Number(approved)} — {(statements > approved ? "يُحسم" : "يُضاف")} {SupervisionChanges.Number(Math.Abs(approved - statements))}");
        }
    }
}
