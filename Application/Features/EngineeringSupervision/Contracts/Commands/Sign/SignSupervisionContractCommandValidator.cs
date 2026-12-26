using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Sign
{
    public class SignSupervisionContractCommandValidator : AbstractValidator<SignSupervisionContractCommand>
    {
        public SignSupervisionContractCommandValidator()
        {
            RuleFor(x => x.Dto.Number).MaximumLength(50).WithMessage("رقم العقد بحد أقصى 50 حرفاً");
            RuleFor(x => x.Dto.ContractDate).Must(v => v != default).WithMessage("تاريخ توقيع العقد مطلوب")
                .Must(v => v.Date <= DateTime.Today).WithMessage("تاريخ توقيع العقد لا يكون في المستقبل");
        }
    }
}
