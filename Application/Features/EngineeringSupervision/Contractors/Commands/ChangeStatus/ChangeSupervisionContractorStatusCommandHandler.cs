using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.ChangeStatus
{
    /// <summary>
    /// إيقاف مقاول أو حرمانه بسبب وقرار ومدة، أو إعادة تفعيله. يمنع العقود الجديدة في كل الأفرع ولا يمسّ القائمة.
    /// </summary>
    public class ChangeSupervisionContractorStatusCommandHandler : IRequestHandler<ChangeSupervisionContractorStatusCommand, SupervisionContractorDto>
    {
        private readonly ISupervisionContractorService _service;
        private readonly SupervisionContractorSupport _support;
        private readonly SupervisionKit _kit;

        public ChangeSupervisionContractorStatusCommandHandler(ISupervisionContractorService service, SupervisionContractorSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractorDto> Handle(ChangeSupervisionContractorStatusCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var entity = await _support.LoadAsync(request.Id);
            var status = (SupervisionContractorStatus)dto.Status;
            if (status == SupervisionContractorStatus.Active && entity.Status == SupervisionContractorStatus.Active)
                throw new InvalidOperationException("المقاول نشط أصلاً");

            var from = SupervisionRules.Name(entity.Status);
            var active = status == SupervisionContractorStatus.Active;
            entity.Status = status;
            entity.StatusReason = active ? null : dto.Reason!.Trim();
            entity.StatusDecisionNumber = active ? null : SupervisionRules.Clean(dto.DecisionNumber);
            entity.StatusDecisionDate = active ? null : dto.DecisionDate?.Date;
            entity.StatusUntil = active ? null : dto.Until?.Date;
            entity.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(entity, dto.RowVersion);

            var details = new List<string?>
            {
                $"{from} ← {SupervisionRules.Name(status)}",
                SupervisionRules.Clean(dto.Reason) is string reason ? $"السبب: {reason}" : null,
                SupervisionRules.Clean(dto.DecisionNumber) is string number ? $"القرار: {number}{(dto.DecisionDate is DateTime d ? $" تاريخ {d:yyyy/MM/dd}" : string.Empty)}" : null,
                active ? null : $"المدة: {(dto.Until is DateTime until ? $"حتى {until:yyyy/MM/dd}" : "حتى إشعار آخر")}"
            };
            await _kit.LogAsync(viewer.User.BranchId, null, SupervisionEntityType.Contractor, entity.Id, SupervisionLogAction.StatusChanged,
                active ? $"أعاد تفعيل {entity.Name}" : status == SupervisionContractorStatus.Banned ? $"حرم {entity.Name} من التعاقد" : $"أوقف {entity.Name}",
                string.Join("\n", details.OfType<string>()));
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}
