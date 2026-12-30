using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Changes
{
    /// <summary>ملاحق العقود: كل ملحق صورة تعاقدية لأمر تغيير معتمد، فأثره وجهة طلبه من الأمر، ولا أثر له بنفسه على العقد</summary>
    public class SupervisionAnnexSupport
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionChangeSupport _changes;

        public SupervisionAnnexSupport(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionChangeSupport changes)
        {
            _service = service;
            _documents = documents;
            _changes = changes;
        }

        /// <summary>أمر يصدر عنه ملحق: معتمد، يغيّر قيمة العقد أو مدته، ولا ملحق له (وفهرس فريد يحرسه)</summary>
        public async Task<SupervisionDocument> OrderForAsync(int changeId, Viewer viewer)
        {
            var order = await _documents.LoadAsync(changeId, viewer, SupervisionDocumentKind.ChangeOrder);
            SupervisionDocumentSupport.EnsureOpen(order);
            SupervisionDocumentSupport.EnsureFits(SupervisionDocumentKind.ContractAnnex, order.Contract!);
            if (order.Status != SupervisionDocumentStatus.Archived)
                throw new InvalidOperationException($"أمر التغيير {order.Number} {SupervisionRules.Name(order.Status)} — يصدر الملحق عن أمر معتمد");
            if (!SupervisionChangeRules.ChangesContract(order.Change!))
                throw new InvalidOperationException("الأمر لا يغيّر قيمة العقد ولا مدته (أيام مبررة وحدها) — لا ملحق له");
            if ((await _service.GetUsingAsync(order.Id)).FirstOrDefault(d => d.Kind == SupervisionDocumentKind.ContractAnnex) is { } annex)
                throw new InvalidOperationException($"لأمر التغيير ملحق: {annex.Number} — عدّله بدل كتابة ملحق ثانٍ");
            return order;
        }

        public async Task<SupervisionContractAnnexDto> DetailAsync(SupervisionDocument document, Viewer viewer)
        {
            var order = (await _service.GetByIdAsync(document.ChangeDocumentId!.Value))!;
            var dto = new SupervisionContractAnnexDto { Document = await _documents.HeaderAsync(document.Id, viewer), Change = await _changes.SourceAsync(order, viewer) };
            if (document.DocumentDate < order.DocumentDate) dto.Document.Warnings.Add($"تاريخ الملحق قبل تاريخ أمر التغيير ({order.DocumentDate:yyyy/MM/dd})");
            return dto;
        }
    }
}
