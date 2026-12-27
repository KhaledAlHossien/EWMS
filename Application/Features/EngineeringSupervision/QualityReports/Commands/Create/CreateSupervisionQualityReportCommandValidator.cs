using FluentValidation;

namespace Application.Features.EngineeringSupervision.QualityReports.Commands.Create
{
    public class CreateSupervisionQualityReportCommandValidator : AbstractValidator<CreateSupervisionQualityReportCommand>
    {
        public CreateSupervisionQualityReportCommandValidator()
        {
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه التقرير");
            RuleFor(x => x.Dto).SetValidator(new SupervisionQualityReportFormValidator());
        }
    }
}
