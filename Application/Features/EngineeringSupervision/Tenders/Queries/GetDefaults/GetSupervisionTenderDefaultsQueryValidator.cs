using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Queries.GetDefaults
{
    public class GetSupervisionTenderDefaultsQueryValidator : AbstractValidator<GetSupervisionTenderDefaultsQuery>
    {
        public GetSupervisionTenderDefaultsQueryValidator()
        {
            RuleFor(x => x.ProjectId).GreaterThan(0).WithMessage("حدد مشروع الإشراف");
            RuleFor(x => x.Path).Must(v => Enum.IsDefined((SupervisionTenderPath)v)).WithMessage(SupervisionTenderFormValidator.PathMessage);
        }
    }
}
