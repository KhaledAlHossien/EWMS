using FluentValidation;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Create
{
    public class CreateSupervisionExecutingBranchCommandValidator : AbstractValidator<CreateSupervisionExecutingBranchCommand>
    {
        public CreateSupervisionExecutingBranchCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionExecutingBranchFormValidator());
        }
    }
}
