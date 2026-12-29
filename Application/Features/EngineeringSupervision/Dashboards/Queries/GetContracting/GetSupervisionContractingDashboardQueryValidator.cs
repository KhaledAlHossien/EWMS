using FluentValidation;

namespace Application.Features.EngineeringSupervision.Dashboards.Queries.GetContracting
{
    public class GetSupervisionContractingDashboardQueryValidator : AbstractValidator<GetSupervisionContractingDashboardQuery>
    {
        public GetSupervisionContractingDashboardQueryValidator() =>
            RuleFor(x => x.Days).InclusiveBetween(1, 365).WithMessage("مدى المواعيد بين يوم و365 يوماً");
    }
}
