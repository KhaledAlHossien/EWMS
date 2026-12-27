using FluentValidation;

namespace Application.Features.EngineeringSupervision.Penalties.Queries.Calculate
{
    public class CalculateSupervisionPenaltyQueryValidator : AbstractValidator<CalculateSupervisionPenaltyQuery>
    {
        public CalculateSupervisionPenaltyQueryValidator()
        {
            RuleFor(x => x.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي تخصه الغرامة");
            RuleFor(x => x.DelayTo).Must(SupervisionPenaltyFormValidator.IsDelayEnd).WithMessage(SupervisionPenaltyFormValidator.DelayEndMessage);
            RuleFor(x => x.JustifiedDays).Must(SupervisionPenaltyFormValidator.AreDays).WithMessage(SupervisionPenaltyFormValidator.DaysMessage);
            RuleFor(x => x.StatementsTotal).Must(SupervisionPenaltyFormValidator.IsTotal).WithMessage(SupervisionPenaltyFormValidator.TotalMessage);
        }
    }
}
