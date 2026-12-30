using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Retender
{
    /// <summary>إعادة طرح عملية فشلت أو أُلغيت: مسودة جديدة بالبيانات نفسها، بلا سعرها السري ولا مواعيدها. مرة واحدة لكل عملية</summary>
    public class RetenderSupervisionTenderCommandHandler : IRequestHandler<RetenderSupervisionTenderCommand, SupervisionTenderDto>
    {
        private readonly ISupervisionTenderService _service;
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public RetenderSupervisionTenderCommandHandler(ISupervisionTenderService service, SupervisionTenderNotices notices, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _service = service;
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(RetenderSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var previous = await _support.LoadOpenAsync(request.Id, viewer);
            if (!SupervisionTenderRules.CanRetender(previous.Status)) throw new InvalidOperationException($"عملية التعاقد {SupervisionRules.Name(previous.Status)} — يُعاد طرح ما فشل أو أُلغي");
            if (await _service.GetRetenderNumberAsync(previous.Id) is string number) throw new InvalidOperationException($"أُعيد طرحها بالرقم {number}");
            await _service.LoadItemsAsync(previous);

            var tender = SupervisionTenderSupport.CopyOf(previous, viewer);
            var ready = SupervisionTenderRules.MarkReady(tender, tender.CreatedAt);
            await _support.AddAsync(tender);
            await _support.LogAsync(tender, SupervisionLogAction.Created, "أعاد طرح", $"العملية السابقة: {previous.Number} ({SupervisionRules.Name(previous.Status)}: {previous.ClosingReason})");
            if (ready) await _notices.ReadyAsync(tender, viewer, tender.CreatedAt);
            return await _support.DetailAsync(tender.Id, viewer);
        }
    }
}
