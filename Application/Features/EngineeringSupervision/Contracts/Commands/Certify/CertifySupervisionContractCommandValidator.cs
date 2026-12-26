using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Certify
{
    public class CertifySupervisionContractCommandValidator : AbstractValidator<CertifySupervisionContractCommand>
    {
        public CertifySupervisionContractCommandValidator()
        {
            RuleFor(x => x.Dto.CertifiedDate).Must(v => v != default).WithMessage("تاريخ تصديق العقد مطلوب")
                .Must(v => v.Date <= DateTime.Today).WithMessage("تاريخ تصديق العقد لا يكون في المستقبل");
        }
    }
}
