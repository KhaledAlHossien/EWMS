using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Approvals;
using Application.Features.EngineeringSupervision.Penalties;
using Application.Features.EngineeringSupervision.PriceMatches;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Submit
{
    /// <summary>
    /// إرسال وثيقة إلكترونية (مسودة أو مرفوضة) إلى موقّعيها: يُفحص اكتمالها ومرحلة عقدها، وتُجمَّد أرقامها المحسوبة، وتُنشأ تواقيعها
    /// من أولها. الإرسال لا يؤرشف: ما كل موقّعيه على الورق ينتظر صورته.
    /// </summary>
    public class SubmitSupervisionDocumentCommandHandler : IRequestHandler<SubmitSupervisionDocumentCommand, SupervisionDocumentDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionApprovalSupport _approvals;
        private readonly SupervisionPriceMatchSupport _prices;
        private readonly SupervisionKit _kit;

        public SubmitSupervisionDocumentCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport support, SupervisionApprovalSupport approvals,
            SupervisionPriceMatchSupport prices, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _approvals = approvals;
            _prices = prices;
            _kit = kit;
        }

        public async Task<SupervisionDocumentDto> Handle(SubmitSupervisionDocumentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _support.LoadAsync(request.Id, viewer);
            SupervisionDocumentSupport.EnsureOpen(document);
            if (!viewer.Has(SupervisionDocumentRules.PermissionsOf(document.Kind).Edit))
                throw new UnauthorizedAccessException("لا تملك صلاحية إرسال هذا النوع من الوثائق للتوقيع");
            var problem = SupervisionDocumentRules.SubmitProblem(await _support.FactsAsync(document))
                ?? SupervisionDocumentRules.ContentProblem(document.Kind, await _service.GetContentAsync(document.Id));
            if (problem != null) throw new InvalidOperationException(problem);

            // أمر التغيير قِيس من عقده في FactsAsync، ويُقاس ثانية عند آخر توقيع
            if (document.Kind == SupervisionDocumentKind.PriceMatch) await _prices.FreezeAsync(document);
            if (document.Kind == SupervisionDocumentKind.PenaltyLetter) SupervisionPenaltySupport.Freeze(document);
            await _approvals.StartAsync(document);
            var now = DateTime.Now;
            document.Status = SupervisionDocumentStatus.PendingSignatures;
            document.SubmittedAt = now;
            document.UpdatedAt = now;
            if (SupervisionDocumentRules.BuildsOnOthers(document.Kind)) document.Contract!.UpdatedAt = now;
            // العملية رمز تزامن عروضها ومحاضرها: علامة تتغير في لحظة إرسال محضرها لا تمر معه، ولا سحب قرار لجنته
            if (document.Tender is { } tender) tender.UpdatedAt = now;
            if (document.Session is { } session) session.CommitteeDocument.UpdatedAt = now;
            await _service.UpdateAsync(document, request.RowVersion);

            await _support.LogAsync(document, SupervisionLogAction.Submitted, "أرسل للتوقيع");
            await _approvals.NotifyStepAsync(document, viewer, now);
            return await _support.HeaderAsync(document.Id, viewer);
        }
    }
}
