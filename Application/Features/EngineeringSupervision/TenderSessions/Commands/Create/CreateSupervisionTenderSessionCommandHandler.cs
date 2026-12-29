using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Commands.Create
{
    /// <summary>محضر جلسة المرحلة التي تعمل فيها العملية الآن؛ محضر واحد لكل مرحلة</summary>
    public class CreateSupervisionTenderSessionCommandHandler : IRequestHandler<CreateSupervisionTenderSessionCommand, SupervisionTenderSessionDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionTenderService _tenderService;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionTenderSessionSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionTenderSessionCommandHandler(ISupervisionDocumentService service, ISupervisionTenderService tenderService, SupervisionTenderSupport tenders,
            SupervisionDocumentSupport documents, SupervisionTenderSessionSupport support, SupervisionKit kit)
        {
            _service = service;
            _tenderService = tenderService;
            _tenders = tenders;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderSessionDto> Handle(CreateSupervisionTenderSessionCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _tenders.LoadOpenAsync(request.Dto.TenderId, viewer);
            var phase = SupervisionTenderRules.PhaseOf(tender.Status)
                ?? throw new InvalidOperationException($"عملية التعاقد {SupervisionRules.Name(tender.Status)} — لا جلسة فض تعمل فيها الآن");
            if ((await _tenderService.GetPapersAsync(tender.Id)).FirstOrDefault(p => p.Kind == (int)SupervisionDocumentKind.TenderSession && p.Phase == (int)phase) is { } other)
                throw new InvalidOperationException($"لجلسة {SupervisionRules.Name(phase)} محضر: {other.Number} ({SupervisionRules.Name((SupervisionDocumentStatus)other.Status)}) — عدّله بدل كتابة محضر ثانٍ");

            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.TenderSession, tender, viewer);
            document.Session = new SupervisionTenderSession { Phase = phase };
            await _support.ApplyAsync(request.Dto, document, tender);
            await _documents.NumberAsync(document);
            // رمز تزامن العملية يحرس محضراً واحداً لكل مرحلة
            tender.UpdatedAt = document.CreatedAt;
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف", $"الجلسة: {SupervisionRules.Name(phase)} — {document.Session.HeldAt:yyyy/MM/dd HH:mm}");
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}
