using FluentValidation;

namespace Application.Features.CentralStudies.Projects.Commands.ReturnFromQuality
{
    public class ReturnStudyProjectFromQualityCommandValidator : AbstractValidator<ReturnStudyProjectFromQualityCommand>
    {
        public ReturnStudyProjectFromQualityCommandValidator() =>
            RuleFor(x => x.Reason).NotEmpty().WithMessage("اذكر سبب إعادة المشروع إلى الأقسام")
                .MaximumLength(1000).WithMessage("السبب لا يتجاوز 1000 حرف");
    }
}
