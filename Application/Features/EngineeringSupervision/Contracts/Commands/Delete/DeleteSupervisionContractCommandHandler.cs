using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Delete
{
    /// <summary>عقد قيد الإعداد أُدخل خطأً (وبنوده معه)</summary>
    public class DeleteSupervisionContractCommandHandler : IRequestHandler<DeleteSupervisionContractCommand, Unit>
    {
        private readonly ISupervisionContractService _service;
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionContractCommandHandler(ISupervisionContractService service, SupervisionContractSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionContractCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadOpenAsync(request.Id, viewer);
            if (contract.Status != SupervisionContractStatus.Preparing)
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} — لا يُحذف، ويُلغى بسبب");
            if (await _service.HasContentAsync(contract.Id))
                throw new InvalidOperationException("للعقد كفالات أو وثائق أو مرفقات — احذفها أولاً أو ألغِ العقد بسبب");
            var (project, label) = (contract.Project, SupervisionContractSupport.Label(contract));
            await _service.DeleteAsync(contract);
            await _kit.LogAsync(project, SupervisionEntityType.Contract, request.Id, SupervisionLogAction.Deleted, $"حذف العقد {label}");
            return Unit.Value;
        }
    }
}
