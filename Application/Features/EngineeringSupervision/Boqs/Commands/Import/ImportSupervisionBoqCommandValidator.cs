using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Boqs.Commands.Import
{
    public class ImportSupervisionBoqCommandValidator : AbstractValidator<ImportSupervisionBoqCommand>
    {
        public ImportSupervisionBoqCommandValidator()
        {
            RuleFor(x => x.Currency).Must(v => Enum.IsDefined((SupervisionCurrency)v)).WithMessage("اختر عملة الأسعار: دولار أو ليرة سورية");
        }
    }
}
