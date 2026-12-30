using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.ImportLines
{
    /// <summary>
    /// كميات المحضر من Excel (البند يُعرف كما في SupervisionItemMatcher). سطر بلا أي كمية يُتجاوز (القالب فيه بنود العقد كلها).
    /// الملف كاملاً أو لا شيء.
    /// </summary>
    public class ImportSupervisionQuantityLinesCommandHandler : IRequestHandler<ImportSupervisionQuantityLinesCommand, SupervisionItemsImportReportDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionQuantityService _quantities;
        private readonly ISupervisionContractService _contracts;
        private readonly ISupervisionQuantitiesSpreadsheet _spreadsheet;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public ImportSupervisionQuantityLinesCommandHandler(ISupervisionDocumentService service, ISupervisionQuantityService quantities,
            ISupervisionContractService contracts, ISupervisionQuantitiesSpreadsheet spreadsheet, SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _service = service;
            _quantities = quantities;
            _contracts = contracts;
            _spreadsheet = spreadsheet;
            _documents = documents;
            _kit = kit;
        }

        public async Task<SupervisionItemsImportReportDto> Handle(ImportSupervisionQuantityLinesCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentRules.QuantityKinds);
            var survey = document.Kind == SupervisionDocumentKind.QuantitySurvey;
            var report = (await _quantities.GetWithLinesAsync(document.Id))!;
            var contractId = document.ContractId!.Value;
            var items = await _contracts.GetItemsAsync(contractId);
            if (items.Count == 0)
                throw new InvalidOperationException(survey ? "العقد بلا بنود — أضف بنوده أولاً"
                    : "العقد بلا بنود — اكتب نسبة الإنجاز في المحضر بلا بنود، أو أضف بنود العقد أولاً");

            var rows = _spreadsheet.Read(request.File, SupervisionItemRules.MaxItems, survey)
                .Where(r => (r.Execution + r.Supervision + r.Survey + r.Contractor + r.Note).Length > 0).ToList();
            if (rows.Count == 0)
                throw new InvalidOperationException($"لا كميات في الملف — املأ عمود {(survey ? "فريق المساحة" : "فريق التنفيذ أو فريق الإشراف")} ثم أعد الرفع");
            var before = SupervisionQuantityRules.Totals(await _quantities.GetMeasuredAsync(contractId), (report.PeriodTo, document.Id));
            var matcher = new SupervisionItemMatcher(items);

            var result = new SupervisionItemsImportReportDto { DryRun = request.DryRun, Total = rows.Count, Amount = 0 };
            var validator = new SupervisionQuantityLineValidator();
            var valid = new List<SupervisionQuantityLineFormDto>();
            foreach (var row in rows)
            {
                List<string> errors = [], warnings = [];
                var item = matcher.Match(row.ItemId, row.Code, row.Description, row.Unit, errors, warnings);
                var line = new SupervisionQuantityLineFormDto
                {
                    ContractItemId = item?.Id ?? 0,
                    ExecutionQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Execution, "كمية فريق التنفيذ", errors, warnings),
                    SupervisionQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Supervision, "كمية فريق الإشراف", errors, warnings),
                    SurveyQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Survey, "كمية فريق المساحة", errors, warnings),
                    ContractorQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Contractor, "كمية المقاول", errors, warnings),
                    Note = row.Note
                };
                if (item != null)
                {
                    if (errors.Count == 0) errors.AddRange(validator.Validate(line).Errors.Select(e => e.ErrorMessage));
                    AddTotalWarning(line, item, report.IsCumulative, before.GetValueOrDefault(item.Id), warnings);
                }
                if (errors.Count == 0)
                {
                    valid.Add(line);
                    result.Amount += SupervisionRules.LineTotal(Measured(line) ?? 0, item!.UnitPrice);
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
            SupervisionQuantitySupport.ApplyLines(report, valid, matcher.ItemIds, survey);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Imported, "استورد بنود",
                $"البنود: {valid.Count}\nقيمتها بأسعار العقد: {SupervisionChanges.Number(result.Amount)}");
            return result;
        }

        private static decimal? Measured(SupervisionQuantityLineFormDto line) =>
            SupervisionQuantityRules.Measured(line.ExecutionQuantity, line.SupervisionQuantity, line.SurveyQuantity);

        private static void AddTotalWarning(SupervisionQuantityLineFormDto line, SupervisionContractItemDto item, bool cumulative, decimal previous, List<string> warnings)
        {
            if (Measured(line) is not decimal measured) return;
            var total = cumulative ? measured : previous + measured;
            if (total > item.CurrentQuantity)
                warnings.Add($"المنفَّذ {SupervisionChanges.Number(total)} أكبر من كمية العقد {SupervisionChanges.Number(item.CurrentQuantity)}");
        }
    }
}
