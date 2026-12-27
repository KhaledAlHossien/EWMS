using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Decide
{
    /// <summary>
    /// الإفراج عن تأمين أو مصادرته بتاريخه، أو التراجع عن القرار بسبب. لا يمنعه انتهاء العقد ولا إلغاء المشروع (فالكفالة تُعاد
    /// بعدهما)، ويمنعه إكمال المشروع.
    /// </summary>
    public class DecideSupervisionGuaranteeCommandHandler : IRequestHandler<DecideSupervisionGuaranteeCommand, SupervisionGuaranteeDto>
    {
        private readonly ISupervisionGuaranteeService _service;
        private readonly SupervisionGuaranteeSupport _support;
        private readonly SupervisionKit _kit;

        public DecideSupervisionGuaranteeCommandHandler(ISupervisionGuaranteeService service, SupervisionGuaranteeSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionGuaranteeDto> Handle(DecideSupervisionGuaranteeCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var guarantee = await _support.LoadAsync(request.Id, viewer);
            var project = guarantee.Contract!.Project;
            if (!SupervisionRules.CanDecideGuarantees(project.Status)) SupervisionRules.EnsureOpen(project);

            var (from, to) = (guarantee.Status, (SupervisionGuaranteeStatus)request.Dto.Status);
            if (!SupervisionRules.NextStatuses(from).Contains(to))
                throw new InvalidOperationException(from == to
                    ? $"التأمين {SupervisionRules.Name(from)} أصلاً"
                    : $"التأمين {SupervisionRules.Name(from)} — تراجع عن القرار أولاً");

            var undo = to == SupervisionGuaranteeStatus.Held;
            var date = undo ? null : request.Dto.Date?.Date;
            if (date < guarantee.IssueDate)
                throw new InvalidOperationException($"تاريخ القرار لا يسبق تاريخ إصدار التأمين ({guarantee.IssueDate:yyyy/MM/dd})");
            var reason = SupervisionRules.Clean(request.Dto.Reason);
            var contract = guarantee.Contract;
            if (to == SupervisionGuaranteeStatus.Released && reason == null && SupervisionRules.ReleaseNeedsReason(guarantee.Kind, contract.Status))
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} ولم يُستلم نهائياً — اكتب سبب الإفراج عن تأمينه النهائي");
            var details = undo
                ? $"السبب: {reason}\nكان: {SupervisionRules.Name(from)} في {guarantee.DecisionDate:yyyy/MM/dd}"
                : $"التاريخ: {date:yyyy/MM/dd}{(reason == null ? string.Empty : $"\nالسبب: {reason}")}";

            guarantee.Status = to;
            guarantee.DecisionDate = date;
            guarantee.DecisionReason = undo ? null : reason;
            guarantee.DecidedByUserId = undo ? null : viewer.Id;
            guarantee.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(guarantee, request.Dto.RowVersion);

            var label = SupervisionGuaranteeSupport.Label(guarantee);
            await _kit.LogAsync(project, SupervisionEntityType.Guarantee, guarantee.Id, SupervisionLogAction.GuaranteeDecided,
                undo ? $"تراجع عن قرار {label}" : to == SupervisionGuaranteeStatus.Released ? $"أفرج عن {label}" : $"صادر {label}", details);
            return await _support.DetailAsync(guarantee.Id, viewer);
        }
    }
}
