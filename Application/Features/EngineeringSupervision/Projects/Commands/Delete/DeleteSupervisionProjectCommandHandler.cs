using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Commands.Delete
{
    /// <summary>مشروع فُتح خطأً ولا شيء فيه بعد (ومعه سجل نشاطه). تعود دراسته إلى «جاهز للتنفيذ»</summary>
    public class DeleteSupervisionProjectCommandHandler : IRequestHandler<DeleteSupervisionProjectCommand, Unit>
    {
        private readonly ISupervisionProjectService _service;
        private readonly SupervisionProjectSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionProjectCommandHandler(ISupervisionProjectService service, SupervisionProjectSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionProjectCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadAsync(request.Id, viewer);
            if (await _service.HasContentAsync(project.Id))
                throw new InvalidOperationException("للمشروع جدول كميات أو عمليات تعاقد أو عقود أو وثائق أو مرفقات — لا يُحذف. ألغه بسبب إن توقف العمل به");
            await _service.DeleteAsync(project);
            await _kit.LogAsync(project.BranchId, null, SupervisionEntityType.Project, request.Id, SupervisionLogAction.Deleted,
                $"حذف مشروع الإشراف {project.Code}", project.Name);
            return Unit.Value;
        }
    }
}
