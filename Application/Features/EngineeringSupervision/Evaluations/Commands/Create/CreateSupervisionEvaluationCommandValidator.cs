using FluentValidation;

namespace Application.Features.EngineeringSupervision.Evaluations.Commands.Create
{
    public class CreateSupervisionEvaluationCommandValidator : AbstractValidator<CreateSupervisionEvaluationCommand>
    {
        public CreateSupervisionEvaluationCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يُقيَّم فيه المقاول");
            RuleFor(x => x.Dto).SetValidator(new SupervisionEvaluationFormValidator());
        }
    }
}
