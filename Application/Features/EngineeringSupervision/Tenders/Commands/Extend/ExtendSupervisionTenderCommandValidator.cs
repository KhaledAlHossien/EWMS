using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Extend
{
    public class ExtendSupervisionTenderCommandValidator : AbstractValidator<ExtendSupervisionTenderCommand>
    {
        public ExtendSupervisionTenderCommandValidator()
        {
            RuleFor(x => x.Dto.ClosesAt).Must(v => v != default).WithMessage("نهاية التقديم الجديدة مطلوبة بالتاريخ والساعة");
            RuleFor(x => x.Dto.Reason).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("سبب التمديد مطلوب")
                .MaximumLength(1000).WithMessage("سبب التمديد بحد أقصى 1000 حرف");
        }
    }
}
