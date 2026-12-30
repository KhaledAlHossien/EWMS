using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.SetExchangeRate
{
    public class SetSupervisionContractExchangeRateCommandValidator : AbstractValidator<SetSupervisionContractExchangeRateCommand>
    {
        public SetSupervisionContractExchangeRateCommandValidator()
        {
            RuleFor(x => x.Dto.UsdToSypRate).Must(SupervisionContractFormValidator.IsExchangeRate).WithMessage(SupervisionContractFormValidator.ExchangeRateHint)
                .PrecisionScale(18, 6, true).WithMessage(SupervisionContractFormValidator.ExchangeRateScaleHint);
        }
    }
}
