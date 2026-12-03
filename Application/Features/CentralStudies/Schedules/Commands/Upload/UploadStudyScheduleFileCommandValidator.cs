using FluentValidation;

namespace Application.Features.CentralStudies.Schedules.Commands.Upload
{
    public class UploadStudyScheduleFileCommandValidator : AbstractValidator<UploadStudyScheduleFileCommand>
    {
        public UploadStudyScheduleFileCommandValidator()
        {
            RuleFor(x => x.ProjectId).GreaterThan(0).WithMessage("المشروع مطلوب");
            RuleFor(x => x.Kind).InclusiveBetween(1, 2).WithMessage("نوع ملف المخطط: 1 PDF أو 2 XML");
        }
    }
}
