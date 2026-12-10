using FluentValidation;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Update
{
    public class UpdateStudySubBeneficiaryCommandValidator : AbstractValidator<UpdateStudySubBeneficiaryCommand>
    {
        public UpdateStudySubBeneficiaryCommandValidator() => RuleFor(x => x.Dto).SetValidator(new StudySubBeneficiaryFormValidator());
    }
}
