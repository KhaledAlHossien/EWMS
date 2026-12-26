using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Boqs;
using Application.Features.Maintenance;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.ImportItems
{
    /// <summary>
    /// بنود العقد من ملف Excel (جدول الكميات بعد أن ملأ المقاول أسعاره). البند يُربط بجدول الكميات المعمول به بكوده، والكود
    /// المكرر في الجدول يُحسم بالوصف، وما لم يُعرف أصله يدخل بنداً خاصاً بالعقد مع تنبيه. الملف كاملاً أو لا شيء.
    /// </summary>
    public class ImportSupervisionContractItemsCommandHandler : IRequestHandler<ImportSupervisionContractItemsCommand, SupervisionItemsImportReportDto>
    {
        private readonly ISupervisionContractService _service;
        private readonly ISupervisionBoqService _boqs;
        private readonly ISupervisionItemsSpreadsheet _spreadsheet;
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public ImportSupervisionContractItemsCommandHandler(ISupervisionContractService service, ISupervisionBoqService boqs, ISupervisionItemsSpreadsheet spreadsheet,
            SupervisionContractSupport support, SupervisionKit kit)
        {
            _service = service;
            _boqs = boqs;
            _spreadsheet = spreadsheet;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionItemsImportReportDto> Handle(ImportSupervisionContractItemsCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadOpenAsync(request.Id, viewer, withItems: true);
            SupervisionContractSupport.EnsureEditable(contract);
            var rows = _spreadsheet.Read(request.File, SupervisionItemRules.MaxItems);

            var boqItems = await _boqs.GetCurrentItemsAsync(contract.ProjectId);
            var byCode = boqItems.ToLookup(i => i.Code, StringComparer.OrdinalIgnoreCase);
            var others = boqItems.Count == 0 ? []
                : SupervisionBoqRules.Contracted(boqItems[0].BoqId, boqItems.Select(i => (i.Id, i.Code)).ToList(),
                    await _service.GetContractedAsync(contract.ProjectId), exceptContractId: contract.Id);
            // البند المحفوظ الذي يبقى بعد الاستيراد يحتفظ برقمه
            var savedByLink = contract.Items.Where(i => i.BoqItemId != null).ToDictionary(i => i.BoqItemId!.Value, i => i.Id);

            var report = new SupervisionItemsImportReportDto { DryRun = request.DryRun, Total = rows.Count };
            var validator = new SupervisionContractItemValidator();
            var valid = new List<SupervisionContractItemFormDto>();
            var linked = new HashSet<int>();
            foreach (var row in rows)
            {
                List<string> errors = [], warnings = [];
                var quantity = SupervisionItemRules.ReadQuantity(row.Quantity, errors, warnings);
                var price = SupervisionItemRules.ReadPrice(row.UnitPrice, errors, warnings);
                if (string.IsNullOrWhiteSpace(row.UnitPrice)) errors.Add("السعر الإفرادي مطلوب في بنود العقد");

                var source = Source(row, byCode[row.Code.Trim()].ToList(), boqItems.Count > 0, warnings);
                if (source != null && !linked.Add(source.Id)) errors.Add("البند مكرر في الملف — بند جدول الكميات يُدرج مرة واحدة في العقد");
                if (source != null && quantity + others.GetValueOrDefault(source.Id) > source.Quantity)
                    warnings.Add($"الكمية مع عقود المشروع الأخرى أكبر من كمية الجدول ({SupervisionChanges.Number(source.Quantity)})");

                var item = new SupervisionContractItemFormDto
                {
                    Id = source != null && savedByLink.TryGetValue(source.Id, out var savedId) ? savedId : null,
                    BoqItemId = source?.Id,
                    Code = row.Code,
                    Description = row.Description,
                    Unit = row.Unit,
                    Quantity = quantity,
                    UnitPrice = price ?? 0
                };
                errors.AddRange(validator.Validate(item).Errors.Select(e => e.ErrorMessage));
                if (errors.Count == 0) valid.Add(item);
                report.Rows.Add(new SupervisionItemsImportRowDto
                {
                    Row = row.Row,
                    Code = row.Code,
                    Description = SupervisionItemRules.Short(source?.Description ?? row.Description, 150),
                    Ok = errors.Count == 0,
                    Message = string.Join(" — ", errors.Count > 0 ? errors : warnings)
                });
            }
            report.Valid = valid.Count;
            report.Amount = valid.Sum(i => SupervisionRules.LineTotal(i.Quantity, i.UnitPrice));
            if (request.DryRun) return report;

            var bad = report.Rows.Where(r => !r.Ok).Select(r => r.Row).ToList();
            if (bad.Count > 0)
                throw new InvalidOperationException($"لم يُحفظ شيء: في الملف أخطاء ({SupervisionItemRules.RowsText(bad)}) — راجع المعاينة وصحّحها ثم أعد الاستيراد");

            // قيمة كانت تتبع البنود تبقى تابعة لها؛ وقيمة كُتبت مستقلة تبقى كما هي (يُنبَّه على الفرق في التفاصيل)
            var follows = contract.Value == SupervisionContractSupport.ItemsTotal(contract);
            await _support.ApplyItemsAsync(contract, valid);
            if (follows) contract.Value = SupervisionContractSupport.ItemsTotal(contract);
            contract.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(contract);
            await _kit.LogAsync(contract.Project, SupervisionEntityType.Contract, contract.Id, SupervisionLogAction.Imported,
                $"استورد بنود العقد {SupervisionContractSupport.Label(contract)}", $"البنود: {valid.Count}\nالمجموع: {SupervisionChanges.Number(report.Amount)}");
            return report;
        }

        /// <summary>بند جدول الكميات الذي يعود إليه السطر: بالكود، وعند تكراره بالوصف أيضاً</summary>
        private static SupervisionBoqItem? Source(SupervisionItemRow row, List<SupervisionBoqItem> sameCode, bool hasBoq, List<string> warnings)
        {
            if (sameCode.Count == 1) return sameCode[0];
            if (sameCode.Count > 1)
            {
                var description = MaintenanceClients.NormalizeName(row.Description);
                var same = sameCode.Where(i => MaintenanceClients.NormalizeName(i.Description) == description).ToList();
                if (same.Count == 1) return same[0];
                warnings.Add("الكود مكرر في جدول الكميات ولم يحسمه الوصف — يدخل بنداً خاصاً بالعقد");
            }
            else if (hasBoq && !string.IsNullOrWhiteSpace(row.Code))
            {
                warnings.Add("ليس في جدول الكميات — يدخل بنداً خاصاً بالعقد");
            }
            return null;
        }
    }
}
