using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderAwards.Commands.Create
{
    /// <summary>كتاب ترسية على محضر الجلسة المالية المؤرشف؛ واحد قيد الإعداد لكل عملية (وكتاب من انسحب فائزه يبقى سجلاً)</summary>
    public class CreateSupervisionTenderAwardCommandHandler : IRequestHandler<CreateSupervisionTenderAwardCommand, SupervisionTenderAwardDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionTenderAwardService _awards;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionTenderAwardSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionTenderAwardCommandHandler(ISupervisionDocumentService service, ISupervisionTenderAwardService awards, SupervisionTenderSupport tenders,
            SupervisionDocumentSupport documents, SupervisionTenderAwardSupport support, SupervisionKit kit)
        {
            _service = service;
            _awards = awards;
            _tenders = tenders;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderAwardDto> Handle(CreateSupervisionTenderAwardCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _tenders.TenderForAsync(SupervisionDocumentKind.TenderAward, request.Dto.TenderId, viewer);
            var session = await _awards.GetFinancialSessionAsync(tender.Id)
                ?? throw new InvalidOperationException("محضر الجلسة المالية لم يُؤرشف — كتاب الترسية بعده");

            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.TenderAward, tender, viewer);
            document.Award = new SupervisionTenderAward { SessionDocumentId = session.DocumentId, Session = session };
            SupervisionTenderAwardSupport.Apply(request.Dto, document, tender);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف",
                $"الفائز: {document.Award.Bid.Contractor.Name}\nالقيمة: {SupervisionChanges.Number(document.Award.Value)} {SupervisionRules.Name(tender.Currency)}");
            return await _support.DetailAsync(document, viewer);
        }
    }
}
