using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Commands.Delete
{
    /// <summary>نسخة لا بنود عقد مربوطة بها؛ وإن كانت المعمول بها عادت أحدث نسخة باقية هي المعمول بها</summary>
    public class DeleteSupervisionBoqCommandHandler : IRequestHandler<DeleteSupervisionBoqCommand, Unit>
    {
        private readonly ISupervisionBoqService _service;
        private readonly SupervisionBoqSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionBoqCommandHandler(ISupervisionBoqService service, SupervisionBoqSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionBoqCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var boq = await _support.LoadAsync(request.Id, viewer);
            SupervisionRules.EnsureOpen(boq.Project);
            if (await _service.InUseAsync(boq.Id))
                throw new InvalidOperationException($"النسخة V{boq.VersionNumber} مربوطة ببنود عقد أو عملية تعاقد أو أمر تغيير — لا تُحذف. أضف نسخة أحدث إن تغيّرت الكميات");
            var (project, version) = (boq.Project, boq.VersionNumber);
            await _service.DeleteAsync(boq);
            await _kit.LogAsync(project, SupervisionEntityType.Boq, request.Id, SupervisionLogAction.Deleted, $"حذف النسخة V{version} من جدول الكميات");
            return Unit.Value;
        }
    }
}
