using System.Globalization;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.Maintenance;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.ImportLines
{
    /// <summary>
    /// كميات المحضر من Excel. البند يُعرف بمعرّفه في القالب، وإلا بكوده، وعند تكرار الكود بالوصف. سطر بلا أي كمية يُتجاوز
    /// (القالب فيه بنود العقد كلها). الملف كاملاً أو لا شيء.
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
            var document = await _documents.LoadDraftAsync(request.Id, viewer, SupervisionDocumentKind.QuantityReport);
            var report = (await _quantities.GetWithLinesAsync(document.Id))!;
            var contractId = document.ContractId!.Value;
            var items = await _contracts.GetItemsAsync(contractId);
            if (items.Count == 0) throw new InvalidOperationException("العقد بلا بنود — اكتب نسبة الإنجاز في المحضر بلا بنود، أو أضف بنود العقد أولاً");

            var rows = _spreadsheet.Read(request.File, SupervisionItemRules.MaxItems)
                .Where(r => (r.Execution + r.Supervision + r.Contractor + r.Note).Length > 0).ToList();
            if (rows.Count == 0) throw new InvalidOperationException("لا كميات في الملف — املأ عمود فريق التنفيذ أو فريق الإشراف ثم أعد الرفع");
            var before = SupervisionQuantityRules.Totals(await _quantities.GetMeasuredAsync(contractId), (report.PeriodTo, document.Id));
            var byId = items.ToDictionary(i => i.Id);
            var byCode = items.ToLookup(i => i.Code, StringComparer.OrdinalIgnoreCase);

            var result = new SupervisionItemsImportReportDto { DryRun = request.DryRun, Total = rows.Count, Amount = 0 };
            var validator = new SupervisionQuantityLineValidator();
            var valid = new List<SupervisionQuantityLineFormDto>();
            var seen = new HashSet<int>();
            foreach (var row in rows)
            {
                List<string> errors = [], warnings = [];
                var item = Match(row, byId, byCode, errors);
                var line = new SupervisionQuantityLineFormDto
                {
                    ContractItemId = item?.Id ?? 0,
                    ExecutionQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Execution, "كمية فريق التنفيذ", errors, warnings),
                    SupervisionQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Supervision, "كمية فريق الإشراف", errors, warnings),
                    ContractorQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Contractor, "كمية المقاول", errors, warnings),
                    Note = row.Note
                };
                if (item != null)
                {
                    if (!seen.Add(item.Id)) errors.Add("البند مكرر في الملف");
                    if (row.Unit.Length > 0 && MaintenanceClients.NormalizeName(row.Unit) != MaintenanceClients.NormalizeName(item.Unit))
                        warnings.Add($"الوحدة في الملف «{SupervisionItemRules.Short(row.Unit, 30)}» ووحدة العقد «{item.Unit}»");
                    if (errors.Count == 0) errors.AddRange(validator.Validate(line).Errors.Select(e => e.ErrorMessage));
                    AddTotalWarning(line, item, report.IsCumulative, before.GetValueOrDefault(item.Id), warnings);
                }
                if (errors.Count == 0)
                {
                    valid.Add(line);
                    result.Amount += SupervisionRules.LineTotal(SupervisionQuantityRules.Measured(line.ExecutionQuantity, line.SupervisionQuantity) ?? 0, item!.UnitPrice);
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
            SupervisionQuantitySupport.ApplyLines(report, valid, byId.Keys.ToHashSet());
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Imported, "استورد بنود",
                $"البنود: {valid.Count}\nقيمتها بأسعار العقد: {SupervisionChanges.Number(result.Amount)}");
            return result;
        }

        private static SupervisionContractItemDto? Match(SupervisionQuantityRow row, Dictionary<int, SupervisionContractItemDto> byId,
            ILookup<string, SupervisionContractItemDto> byCode, List<string> errors)
        {
            var code = row.Code.Trim();
            if (row.ItemId.Length > 0)
            {
                if (!int.TryParse(row.ItemId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || !byId.TryGetValue(id, out var item))
                {
                    errors.Add("معرّف البند لا يخص هذا العقد — نزّل قالب المحضر من النظام");
                    return null;
                }
                // نسخ ولصق أزاح الأعمدة: الكود شاهد على أن السطر هو البند نفسه
                if (code.Length > 0 && !string.Equals(code, item.Code, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"كود السطر «{SupervisionItemRules.Short(code, 50)}» غير كود البند الذي يشير إليه معرّفه «{item.Code}»");
                    return null;
                }
                return item;
            }
            if (code.Length == 0)
            {
                errors.Add("كود البند مطلوب");
                return null;
            }
            var same = byCode[code].ToList();
            if (same.Count > 1)
            {
                var description = MaintenanceClients.NormalizeName(row.Description);
                same = same.Where(i => MaintenanceClients.NormalizeName(i.Description) == description).ToList();
                if (same.Count != 1) errors.Add("الكود مكرر في العقد ولم يحسمه الوصف — نزّل قالب المحضر من النظام (فيه معرّف كل بند)");
            }
            else if (same.Count == 0)
            {
                errors.Add("البند غير موجود في العقد");
            }
            return same.Count == 1 ? same[0] : null;
        }

        private static void AddTotalWarning(SupervisionQuantityLineFormDto line, SupervisionContractItemDto item, bool cumulative, decimal previous, List<string> warnings)
        {
            if (SupervisionQuantityRules.Measured(line.ExecutionQuantity, line.SupervisionQuantity) is not decimal measured) return;
            var total = cumulative ? measured : previous + measured;
            if (total > item.Quantity)
                warnings.Add($"المنفَّذ {SupervisionChanges.Number(total)} أكبر من كمية العقد {SupervisionChanges.Number(item.Quantity)}");
        }
    }
}
