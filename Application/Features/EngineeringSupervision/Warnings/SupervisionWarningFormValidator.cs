using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Warnings
{
    public class SupervisionWarningFormValidator : AbstractValidator<SupervisionWarningFormDto>
    {
        public SupervisionWarningFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.Reason).Must(v => Enum.IsDefined((SupervisionWarningReason)v)).WithMessage("اختر المخالفة التي يُنذر المقاول بها");
            RuleFor(x => x.RequiredAction).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("المطلوب من المقاول مطلوب")
                .MaximumLength(1000).WithMessage("المطلوب من المقاول بحد أقصى 1000 حرف");
            RuleFor(x => x.Deadline).NotEmpty().WithMessage("مهلة الإنذار مطلوبة")
                .Must((x, deadline) => deadline == default || deadline.Date >= x.DocumentDate.Date).WithMessage("مهلة الإنذار لا تسبق تاريخ كتابه")
                .Must(deadline => deadline.Date <= DateTime.Today.AddYears(2)).WithMessage("مهلة الإنذار أبعد من سنتين — راجع التاريخ");
        }
    }
}
