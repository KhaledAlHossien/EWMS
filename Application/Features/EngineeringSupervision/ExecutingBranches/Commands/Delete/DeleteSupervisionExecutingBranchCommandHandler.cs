using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Delete
{
    public class DeleteSupervisionExecutingBranchCommandHandler : IRequestHandler<DeleteSupervisionExecutingBranchCommand, Unit>
    {
        private readonly ISupervisionExecutingBranchService _service;
        private readonly SupervisionExecutingBranchSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionExecutingBranchCommandHandler(ISupervisionExecutingBranchService service, SupervisionExecutingBranchSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionExecutingBranchCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            if (await _service.InUseAsync(entity.Id))
                throw new InvalidOperationException("لا يُحذف فرع تنفيذي مستعمل في مشاريع — عطّله ليختفي من قائمة الاختيار");
            await _service.DeleteAsync(entity);
            await _kit.LogAsync(entity.BranchId, null, SupervisionEntityType.ExecutingBranch, request.Id, SupervisionLogAction.Deleted,
                $"حذف الفرع التنفيذي {entity.Name}");
            return Unit.Value;
        }
    }
}
