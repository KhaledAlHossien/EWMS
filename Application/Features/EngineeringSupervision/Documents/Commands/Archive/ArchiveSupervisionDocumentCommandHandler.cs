using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Archive
{
    /// <summary>
    /// أرشفة وثيقة من أي نوع بعد رفع صورتها الموقّعة: تُقفل، ويثبت أثرها على العقد في الحفظ نفسه (المباشرة وانتهاء الأعمال
    /// ومتراكم الكميات).
    /// </summary>
    public class ArchiveSupervisionDocumentCommandHandler : IRequestHandler<ArchiveSupervisionDocumentCommand, SupervisionDocumentDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionAttachmentService _attachments;
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionDocumentEffects _effects;
        private readonly SupervisionKit _kit;

        public ArchiveSupervisionDocumentCommandHandler(ISupervisionDocumentService service, ISupervisionAttachmentService attachments,
            SupervisionDocumentSupport support, SupervisionDocumentEffects effects, SupervisionKit kit)
        {
            _service = service;
            _attachments = attachments;
            _support = support;
            _effects = effects;
            _kit = kit;
        }

        public async Task<SupervisionDocumentDto> Handle(ArchiveSupervisionDocumentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _support.LoadDraftAsync(request.Id, viewer);
            SupervisionDocumentSupport.EnsureCanArchive(document, viewer);
            var problem = SupervisionDocumentRules.ArchiveProblem(document.Kind, await _attachments.CountScansAsync(document.Id) > 0,
                document.Visit is not { EnteredAt: null }, document.Contract?.Status, document.Contract?.CommencementDate, document.EffectiveDate);
            if (problem != null) throw new InvalidOperationException(problem);

            var now = DateTime.Now;
            await _effects.ApplyAsync(document, now);
            document.Status = SupervisionDocumentStatus.Archived;
            document.UpdatedAt = now;
            await _service.UpdateAsync(document, request.RowVersion);
            await _support.LogAsync(document, SupervisionLogAction.Archived, "أرشف",
                document.EffectiveDate is DateTime effective ? $"التاريخ المعتمد: {effective:yyyy/MM/dd}" : null);
            await _effects.NotifyArchivedAsync(document, viewer, now);
            return await _support.HeaderAsync(document.Id, viewer);
        }
    }
}
