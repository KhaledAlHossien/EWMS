using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Boqs.Commands.Create
{
    public class CreateSupervisionBoqCommandValidator : AbstractValidator<CreateSupervisionBoqCommand>
    {
        public CreateSupervisionBoqCommandValidator()
        {
            RuleFor(x => x.Dto.Currency).Must(v => Enum.IsDefined((SupervisionCurrency)v)).WithMessage("اختر العملة: دولار أو ليرة سورية");
            RuleFor(x => x.Dto.Items).Must(v => v is { Count: > 0 }).WithMessage("أضف بنداً واحداً على الأقل");
            RuleFor(x => x.Dto.Items).MustBeValidItems(new SupervisionBoqItemValidator());
        }
    }
}
