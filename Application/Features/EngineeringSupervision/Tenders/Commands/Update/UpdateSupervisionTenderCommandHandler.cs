using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Update
{
    /// <summary>مسودة فقط؛ والمعتمد يُعاد إليها بسبب</summary>
    public class UpdateSupervisionTenderCommandHandler : IRequestHandler<UpdateSupervisionTenderCommand, SupervisionTenderDto>
    {
        private readonly ISupervisionTenderService _service;
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionTenderCommandHandler(ISupervisionTenderService service, SupervisionTenderNotices notices, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _service = service;
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(UpdateSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionTenderRules.Ensure(tender, SupervisionTenderStatus.Draft, "يُعدَّل الطلب");
            var before = await _support.DetailAsync(tender.Id, viewer);
            if (request.Dto.Items != null) await _service.LoadItemsAsync(tender);
            await _support.ApplyAsync(request.Dto, tender, viewer);
            var now = DateTime.Now;
            tender.UpdatedAt = now;
            var ready = SupervisionTenderRules.MarkReady(tender, now);
            await _service.UpdateAsync(tender, request.Dto.RowVersion);

            var after = await _support.DetailAsync(tender.Id, viewer);
            var changes = SupervisionTenderChanges.Between(before, after);
            if (changes.Any) await _support.LogAsync(tender, SupervisionLogAction.Edited, "عدّل", changes.Text);
            if (ready) await _notices.ReadyAsync(tender, viewer, now);
            return after;
        }
    }
}
