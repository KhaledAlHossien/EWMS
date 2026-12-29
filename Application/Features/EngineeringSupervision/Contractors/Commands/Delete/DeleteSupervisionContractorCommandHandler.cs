using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.Delete
{
    public class DeleteSupervisionContractorCommandHandler : IRequestHandler<DeleteSupervisionContractorCommand, Unit>
    {
        private readonly ISupervisionContractorService _service;
        private readonly SupervisionContractorSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionContractorCommandHandler(ISupervisionContractorService service, SupervisionContractorSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionContractorCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id);
            if (await _service.InUseAsync(entity.Id))
                throw new InvalidOperationException("لا يُحذف مقاول له عقود أو عروض — أوقفه بسبب إن لم يعد يُتعاقد معه");
            await _service.DeleteAsync(entity);
            await _kit.LogAsync(viewer.User.BranchId, null, SupervisionEntityType.Contractor, request.Id, SupervisionLogAction.Deleted, $"حذف {entity.Name}");
            return Unit.Value;
        }
    }
}
