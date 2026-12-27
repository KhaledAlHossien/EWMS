using FluentValidation;

namespace Application.Features.EngineeringSupervision.Materials.Commands.Update
{
    public class UpdateSupervisionMaterialReportCommandValidator : AbstractValidator<UpdateSupervisionMaterialReportCommand>
    {
        public UpdateSupervisionMaterialReportCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionMaterialReportFormValidator());
    }
}
