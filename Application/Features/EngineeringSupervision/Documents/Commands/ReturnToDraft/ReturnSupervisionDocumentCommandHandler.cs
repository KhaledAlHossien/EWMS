using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Visits;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.ReturnToDraft
{
    /// <summary>
    /// وثيقة مؤرشفة تعود مسودة لتصحيحها ويُتراجع عن أثرها، أو وثيقة بانتظار التواقيع تُسحب، أو زيارة ملغاة تعود مخططة؛ بسبب.
    /// التواقيع الإلكترونية تُمحى ويبقى خبرها في السجل.
    /// </summary>
    public class ReturnSupervisionDocumentCommandHandler : IRequestHandler<ReturnSupervisionDocumentCommand, SupervisionDocumentDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionDocumentEffects _effects;
        private readonly SupervisionVisitNotices _visits;
        private readonly SupervisionKit _kit;

        public ReturnSupervisionDocumentCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport support,
            SupervisionDocumentEffects effects, SupervisionVisitNotices visits, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _effects = effects;
            _visits = visits;
            _kit = kit;
        }

        public async Task<SupervisionDocumentDto> Handle(ReturnSupervisionDocumentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _support.LoadAsync(request.Id, viewer);
            SupervisionDocumentSupport.EnsureOpen(document);
            SupervisionDocumentSupport.EnsureCanReturn(document, viewer);
            if (SupervisionDocumentRules.ReturnProblem(await _support.FactsAsync(document)) is string problem) throw new InvalidOperationException(problem);

            var now = DateTime.Now;
            var from = document.Status;
            if (from == SupervisionDocumentStatus.Archived)
            {
                if (await _service.GetLiveDependantAsync(document) is { } built)
                    throw new InvalidOperationException($"بُني عليها {SupervisionRules.Name(built.Kind)} {built.Number} — أعده إلى مسودة أولاً");
                await _effects.UndoAsync(document, now);
            }
            SupervisionDocumentSupport.ToDraft(document);
            document.StatusReason = request.Dto.Reason.Trim();
            document.UpdatedAt = now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);
            await _support.LogAsync(document, SupervisionLogAction.StatusChanged,
                from == SupervisionDocumentStatus.PendingSignatures ? "سحب من التوقيع:" : "أعاد إلى مسودة:", $"السبب: {document.StatusReason}");
            if (from == SupervisionDocumentStatus.Cancelled) await _visits.AssignedAsync(document, SupervisionVisitNotices.StaffOf(document), viewer, now);
            return await _support.HeaderAsync(document.Id, viewer);
        }
    }
}
