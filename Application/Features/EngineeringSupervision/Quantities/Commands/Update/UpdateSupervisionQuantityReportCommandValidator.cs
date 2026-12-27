using FluentValidation;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Update
{
    public class UpdateSupervisionQuantityReportCommandValidator : AbstractValidator<UpdateSupervisionQuantityReportCommand>
    {
        public UpdateSupervisionQuantityReportCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionQuantityReportFormValidator());
    }
}
