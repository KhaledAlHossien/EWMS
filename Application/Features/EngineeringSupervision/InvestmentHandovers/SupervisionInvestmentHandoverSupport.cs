using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers
{
    /// <summary>ما تتشاركه عمليات محاضر التسليم للاستثمار</summary>
    public class SupervisionInvestmentHandoverSupport
    {
        private readonly ISupervisionInvestmentHandoverService _service;
        private readonly SupervisionDocumentSupport _documents;

        public SupervisionInvestmentHandoverSupport(ISupervisionInvestmentHandoverService service, SupervisionDocumentSupport documents)
        {
            _service = service;
            _documents = documents;
        }

        public static void Apply(SupervisionInvestmentHandoverFormDto dto, SupervisionDocument document)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            var handover = document.InvestmentHandover!;
            handover.IsFinal = dto.IsFinal;
            handover.Works = dto.Works.Trim();
            handover.Condition = SupervisionRules.Clean(dto.Condition);
            handover.DelivererName = SupervisionRules.Clean(dto.DelivererName);
            handover.DelivererTitle = SupervisionRules.Clean(dto.DelivererTitle);
            handover.ReceiverName = SupervisionRules.Clean(dto.ReceiverName);
            handover.ReceiverTitle = SupervisionRules.Clean(dto.ReceiverTitle);
        }

        public async Task<List<SupervisionInvestmentHandoverDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer) =>
            SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);

        public async Task<SupervisionInvestmentHandoverDto> DetailAsync(int id, Viewer viewer)
        {
            var header = await _documents.HeaderAsync(id, viewer);
            var dto = (await _service.GetDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.InvestmentHandover);
            dto.Document = header;
            if (header.Status == (int)SupervisionDocumentStatus.Archived) return dto;
            if (dto.IsFinal && header.Contract!.WarrantyStart == null) header.Warnings.Add("تسليم نهائي للاستثمار قبل الاستلام المؤقت للعقد");
            if (dto.DelivererName == null || dto.ReceiverName == null) header.Warnings.Add("لم يُكتب اسم المسلّم أو المستلم — يوقّعان المحضر على الورق");
            return dto;
        }
    }
}
