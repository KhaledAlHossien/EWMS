using FluentValidation;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Create
{
    public class CreateSupervisionQuantityReportCommandValidator : AbstractValidator<CreateSupervisionQuantityReportCommand>
    {
        public CreateSupervisionQuantityReportCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه المحضر");
            RuleFor(x => x.Dto).SetValidator(new SupervisionQuantityReportFormValidator());
        }
    }
}
