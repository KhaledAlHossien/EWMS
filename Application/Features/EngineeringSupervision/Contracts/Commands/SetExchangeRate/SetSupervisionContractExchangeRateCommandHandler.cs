using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.SetExchangeRate
{
    /// <summary>
    /// سعر الصرف وحده، بعد التوقيع أيضاً ومشروعه مفتوح: لا يغيّر قيمة العقد ولا غرامته ولا تأميناته، وبه يُحسب إنجاز مشروع عقوده
    /// بعملتين. القديم والجديد في السجل.
    /// </summary>
    public class SetSupervisionContractExchangeRateCommandHandler : IRequestHandler<SetSupervisionContractExchangeRateCommand, SupervisionContractDto>
    {
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public SetSupervisionContractExchangeRateCommandHandler(SupervisionContractSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(SetSupervisionContractExchangeRateCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _support.LoadOpenAsync(request.Id, viewer);
            if (!SupervisionRules.TakesExchangeRate(contract.Currency, contract.Status))
                throw new InvalidOperationException(contract.Currency == SupervisionCurrency.Usd
                    ? $"العقد {SupervisionRules.Name(contract.Status)} — لا يدخل في إنجاز المشروع، فلا سعر صرف له"
                    : "العقد بالليرة السورية — سعر الصرف لعقد بالدولار");

            var changes = new SupervisionChanges().Add("سعر الصرف", contract.UsdToSypRate, request.Dto.UsdToSypRate);
            if (!changes.Any) return await _support.DetailAsync(contract.Id, viewer);
            contract.UsdToSypRate = request.Dto.UsdToSypRate;
            return await _support.SaveActionAsync(contract, request.Dto.RowVersion, viewer, SupervisionLogAction.Edited,
                $"كتب سعر صرف العقد {SupervisionContractSupport.Label(contract)}", changes.Text);
        }
    }
}
