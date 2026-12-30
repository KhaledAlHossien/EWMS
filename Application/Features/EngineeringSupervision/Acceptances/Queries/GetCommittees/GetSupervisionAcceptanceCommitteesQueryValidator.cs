using FluentValidation;

namespace Application.Features.EngineeringSupervision.Acceptances.Queries.GetCommittees
{
    public class GetSupervisionAcceptanceCommitteesQueryValidator : AbstractValidator<GetSupervisionAcceptanceCommitteesQuery>
    {
        public GetSupervisionAcceptanceCommitteesQueryValidator()
        {
            RuleFor(x => x.Kind).Must(SupervisionAcceptanceRules.IsAcceptance).WithMessage("اختر نوع المحضر: استلام مؤقت (45) أو نهائي (48)");
        }
    }
}
