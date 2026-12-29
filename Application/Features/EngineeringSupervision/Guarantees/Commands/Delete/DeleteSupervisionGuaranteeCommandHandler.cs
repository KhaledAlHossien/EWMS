using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Delete
{
    /// <summary>تأمين محجوز أُدخل خطأً. المفرج عنه والمصادر قرار مسجَّل لا يُحذف</summary>
    public class DeleteSupervisionGuaranteeCommandHandler : IRequestHandler<DeleteSupervisionGuaranteeCommand, Unit>
    {
        private readonly ISupervisionGuaranteeService _service;
        private readonly SupervisionGuaranteeSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionGuaranteeCommandHandler(ISupervisionGuaranteeService service, SupervisionGuaranteeSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionGuaranteeCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var guarantee = await _support.LoadHeldAsync(request.Id, viewer);
            if (await _service.HasFilesAsync(guarantee.Id)) throw new InvalidOperationException("للتأمين مرفقات — احذفها أولاً");
            var (project, label) = (SupervisionGuaranteeSupport.ProjectOf(guarantee), SupervisionGuaranteeSupport.Label(guarantee));
            await _service.DeleteAsync(guarantee);
            await _kit.LogAsync(project, SupervisionEntityType.Guarantee, request.Id, SupervisionLogAction.Deleted, $"حذف {label}");
            return Unit.Value;
        }
    }
}
