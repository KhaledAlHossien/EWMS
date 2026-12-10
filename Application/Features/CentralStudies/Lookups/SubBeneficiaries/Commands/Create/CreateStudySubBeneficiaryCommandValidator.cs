using FluentValidation;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Create
{
    public class CreateStudySubBeneficiaryCommandValidator : AbstractValidator<CreateStudySubBeneficiaryCommand>
    {
        public CreateStudySubBeneficiaryCommandValidator() => RuleFor(x => x.Dto).SetValidator(new StudySubBeneficiaryFormValidator());
    }
}
