using Application.Features.EngineeringSupervision.Contracts;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract
{
    public class CreateSupervisionTenderContractCommandValidator : AbstractValidator<CreateSupervisionTenderContractCommand>
    {
        public CreateSupervisionTenderContractCommandValidator()
        {
            RuleFor(x => x.Dto.UsdToSypRate).Must(v => v is null || SupervisionContractFormValidator.IsExchangeRate(v.Value))
                .WithMessage(SupervisionContractFormValidator.ExchangeRateHint)
                .PrecisionScale(18, 6, true).WithMessage(SupervisionContractFormValidator.ExchangeRateScaleHint);
        }
    }
}
