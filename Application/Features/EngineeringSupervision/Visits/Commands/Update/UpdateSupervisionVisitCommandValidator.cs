using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Update
{
    public class UpdateSupervisionVisitCommandValidator : AbstractValidator<UpdateSupervisionVisitCommand>
    {
        public UpdateSupervisionVisitCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionVisitFormValidator());
    }
}
