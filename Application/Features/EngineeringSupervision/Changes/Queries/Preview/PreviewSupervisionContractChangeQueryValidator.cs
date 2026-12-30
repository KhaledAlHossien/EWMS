using FluentValidation;

namespace Application.Features.EngineeringSupervision.Changes.Queries.Preview
{
    public class PreviewSupervisionContractChangeQueryValidator : AbstractValidator<PreviewSupervisionContractChangeQuery>
    {
        public PreviewSupervisionContractChangeQueryValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه أمر التغيير");
            RuleFor(x => x.Dto).SetValidator(new SupervisionChangeEffectValidator());
        }
    }
}
