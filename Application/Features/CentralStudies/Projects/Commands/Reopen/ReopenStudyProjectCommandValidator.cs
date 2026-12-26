using FluentValidation;

namespace Application.Features.CentralStudies.Projects.Commands.Reopen
{
    public class ReopenStudyProjectCommandValidator : AbstractValidator<ReopenStudyProjectCommand>
    {
        public ReopenStudyProjectCommandValidator()
        {
            RuleFor(x => x.Dto.Reason).NotEmpty().WithName("reason").WithMessage("اذكر سبب إعادة فتح المشروع")
                .MaximumLength(1000).WithMessage("السبب لا يتجاوز 1000 حرف");
            RuleFor(x => x.Dto.PlannedEndDate).NotEmpty().WithName("plannedEndDate").WithMessage("حدد نهاية مخططة للإصدار الجديد")
                .Must(d => d.Date >= DateTime.Today).WithMessage("النهاية المخططة للإصدار الجديد اليوم أو بعده");
        }
    }
}
