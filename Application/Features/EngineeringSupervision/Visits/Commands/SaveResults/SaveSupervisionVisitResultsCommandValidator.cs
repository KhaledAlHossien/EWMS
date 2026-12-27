using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits.Commands.SaveResults
{
    public class SaveSupervisionVisitResultsCommandValidator : AbstractValidator<SaveSupervisionVisitResultsCommand>
    {
        public SaveSupervisionVisitResultsCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionVisitResultsValidator());
    }
}
