using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>رأس نموذج فيه مصدر وأسماء (يُضمَّن بـ Include)</summary>
    public class SupervisionPaperHeaderValidator : AbstractValidator<ISupervisionDocumentForm>
    {
        public SupervisionPaperHeaderValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.Source).Must(v => Enum.IsDefined((SupervisionDocumentSource)v)).WithMessage(SupervisionDocumentRules.SourceMissing);
            RuleFor(x => x.People).MustBeValidPeople();
        }
    }
}
