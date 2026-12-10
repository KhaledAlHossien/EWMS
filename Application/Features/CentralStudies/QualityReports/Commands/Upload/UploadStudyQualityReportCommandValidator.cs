using FluentValidation;

namespace Application.Features.CentralStudies.QualityReports.Commands.Upload
{
    public class UploadStudyQualityReportCommandValidator : AbstractValidator<UploadStudyQualityReportCommand>
    {
        public UploadStudyQualityReportCommandValidator()
        {
            RuleFor(x => x.TaskId).GreaterThan(0).WithMessage("المهمة مطلوبة");
        }
    }
}
