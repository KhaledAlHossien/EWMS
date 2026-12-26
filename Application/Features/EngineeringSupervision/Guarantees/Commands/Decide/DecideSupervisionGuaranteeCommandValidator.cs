using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Decide
{
    public class DecideSupervisionGuaranteeCommandValidator : AbstractValidator<DecideSupervisionGuaranteeCommand>
    {
        public DecideSupervisionGuaranteeCommandValidator()
        {
            RuleFor(x => x.Dto.Status).Must(v => Enum.IsDefined((SupervisionGuaranteeStatus)v)).WithMessage("اختر القرار: إفراج أو مصادرة أو تراجع");
            RuleFor(x => x.Dto.Date).Must(v => v != null).When(x => x.Dto.Status != (int)SupervisionGuaranteeStatus.Held).WithMessage("تاريخ القرار مطلوب")
                .Must(v => v == null || v.Value.Date <= DateTime.Today).WithMessage("تاريخ القرار لا يكون في المستقبل");
            RuleFor(x => x.Dto.Reason).Must(v => !string.IsNullOrWhiteSpace(v)).When(x => x.Dto.Status != (int)SupervisionGuaranteeStatus.Released)
                .WithMessage("السبب مطلوب للمصادرة وللتراجع عن القرار");
            RuleFor(x => x.Dto.Reason).MaximumLength(500).WithMessage("السبب بحد أقصى 500 حرف");
        }
    }
}
