using FluentValidation;

namespace Application.Features.EngineeringSupervision.Evaluations.Commands.Update
{
    public class UpdateSupervisionEvaluationCommandValidator : AbstractValidator<UpdateSupervisionEvaluationCommand>
    {
        public UpdateSupervisionEvaluationCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionEvaluationFormValidator());
    }
}
