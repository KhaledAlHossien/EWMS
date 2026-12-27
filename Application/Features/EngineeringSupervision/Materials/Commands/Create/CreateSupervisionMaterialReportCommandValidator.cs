using FluentValidation;

namespace Application.Features.EngineeringSupervision.Materials.Commands.Create
{
    public class CreateSupervisionMaterialReportCommandValidator : AbstractValidator<CreateSupervisionMaterialReportCommand>
    {
        public CreateSupervisionMaterialReportCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه التقرير");
            RuleFor(x => x.Dto).SetValidator(new SupervisionMaterialReportFormValidator());
        }
    }
}
