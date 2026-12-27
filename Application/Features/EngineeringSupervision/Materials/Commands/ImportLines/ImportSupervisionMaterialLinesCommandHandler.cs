using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Commands.ImportLines
{
    /// <summary>مواد المطابقة من Excel، الملف كاملاً أو لا شيء. المنفذة والمعادة إن تُركتا فارغتين فهما 0</summary>
    public class ImportSupervisionMaterialLinesCommandHandler : IRequestHandler<ImportSupervisionMaterialLinesCommand, SupervisionItemsImportReportDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionMaterialService _materials;
        private readonly ISupervisionMaterialsSpreadsheet _spreadsheet;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionKit _kit;

        public ImportSupervisionMaterialLinesCommandHandler(ISupervisionDocumentService service, ISupervisionMaterialService materials,
            ISupervisionMaterialsSpreadsheet spreadsheet, SupervisionDocumentSupport documents, SupervisionKit kit)
        {
            _service = service;
            _materials = materials;
            _spreadsheet = spreadsheet;
            _documents = documents;
            _kit = kit;
        }

        public async Task<SupervisionItemsImportReportDto> Handle(ImportSupervisionMaterialLinesCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentRules.MaterialKinds);
            var rows = _spreadsheet.Read(request.File, SupervisionItemRules.MaxItems);

            var result = new SupervisionItemsImportReportDto { DryRun = request.DryRun, Total = rows.Count };
            var validator = new SupervisionMaterialLineValidator();
            var valid = new List<SupervisionMaterialLineFormDto>();
            foreach (var row in rows)
            {
                List<string> errors = [], warnings = [];
                var withdrawn = SupervisionItemRules.ReadOptionalQuantity(row.Withdrawn, "الكمية المسحوبة", errors, warnings);
                if (string.IsNullOrWhiteSpace(row.Withdrawn)) errors.Add("الكمية المسحوبة مطلوبة");
                var line = new SupervisionMaterialLineFormDto
                {
                    MaterialCode = row.Code,
                    Material = row.Material,
                    Unit = row.Unit,
                    WithdrawnQuantity = withdrawn ?? 0,
                    ExecutedQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Executed, "الكمية المنفذة", errors, warnings) ?? 0,
                    ReturnedQuantity = SupervisionItemRules.ReadOptionalQuantity(row.Returned, "الكمية المعادة", errors, warnings) ?? 0,
                    UnitPrice = SupervisionItemRules.ReadPrice(row.UnitPrice, errors, warnings),
                    ProposedAction = row.Action
                };
                errors.AddRange(validator.Validate(line).Errors.Select(e => e.ErrorMessage));
                var difference = SupervisionMaterialSupport.Difference(line.WithdrawnQuantity, line.ExecutedQuantity, line.ReturnedQuantity);
                if (difference < 0) warnings.Add($"المنفَّذ والمعاد أكبر من المسحوب بمقدار {SupervisionChanges.Number(-difference)}");
                else if (difference > 0 && string.IsNullOrWhiteSpace(line.ProposedAction)) warnings.Add($"فرق {SupervisionChanges.Number(difference)} بلا إجراء مقترح");
                if (errors.Count == 0)
                {
                    valid.Add(line);
                    if (line.UnitPrice is decimal price) result.Amount = (result.Amount ?? 0) + SupervisionRules.LineTotal(difference, price);
                }
                result.Rows.Add(new SupervisionItemsImportRowDto
                {
                    Row = row.Row,
                    Code = row.Code,
                    Description = SupervisionItemRules.Short(row.Material, 150),
                    Ok = errors.Count == 0,
                    Message = string.Join(" — ", errors.Count > 0 ? errors : warnings)
                });
            }
            result.Valid = valid.Count;
            if (request.DryRun) return result;

            SupervisionItemRules.EnsureNoBadRows(result);
            SupervisionMaterialSupport.ApplyLines((await _materials.GetWithLinesAsync(document.Id))!, valid);
            document.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Imported, "استورد مواد", $"المواد: {valid.Count}");
            return result;
        }
    }
}
