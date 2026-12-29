using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Delete
{
    /// <summary>مسودة بلا مرفقات؛ وما بعدها يُلغى بسبب</summary>
    public class DeleteSupervisionTenderCommandHandler : IRequestHandler<DeleteSupervisionTenderCommand, Unit>
    {
        private readonly ISupervisionTenderService _service;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionTenderCommandHandler(ISupervisionTenderService service, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            if (!SupervisionTenderRules.IsEditable(tender.Status))
                throw new InvalidOperationException($"عملية التعاقد {SupervisionRules.Name(tender.Status)} — تُحذف المسودة فقط، وغيرها يُلغى بسبب");
            if (await _service.HasAttachmentsAsync(tender.Id)) throw new InvalidOperationException("للطلب مرفقات — احذفها أولاً");
            await _service.LoadItemsAsync(tender);
            await _service.DeleteAsync(tender);
            await _support.LogAsync(tender, SupervisionLogAction.Deleted, "حذف");
            return Unit.Value;
        }
    }
}
