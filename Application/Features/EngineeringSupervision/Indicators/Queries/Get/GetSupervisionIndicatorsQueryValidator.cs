using FluentValidation;

namespace Application.Features.EngineeringSupervision.Indicators.Queries.Get
{
    public class GetSupervisionIndicatorsQueryValidator : AbstractValidator<GetSupervisionIndicatorsQuery>
    {
        public GetSupervisionIndicatorsQueryValidator() => RuleFor(x => x.Filter).SetValidator(new SupervisionIndicatorFilterValidator());
    }
}
