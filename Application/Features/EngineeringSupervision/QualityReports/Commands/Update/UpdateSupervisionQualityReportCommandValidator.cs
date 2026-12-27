using FluentValidation;

namespace Application.Features.EngineeringSupervision.QualityReports.Commands.Update
{
    public class UpdateSupervisionQualityReportCommandValidator : AbstractValidator<UpdateSupervisionQualityReportCommand>
    {
        public UpdateSupervisionQualityReportCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionQualityReportFormValidator());
    }
}
