using FluentValidation;

namespace Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Update
{
    public class UpdateSupervisionExecutingBranchCommandValidator : AbstractValidator<UpdateSupervisionExecutingBranchCommand>
    {
        public UpdateSupervisionExecutingBranchCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionExecutingBranchFormValidator());
        }
    }
}
