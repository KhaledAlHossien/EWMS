using FluentValidation;

namespace Application.Features.CentralStudies.Schedules.Commands.Return
{
    public class ReturnStudyScheduleCommandValidator : AbstractValidator<ReturnStudyScheduleCommand>
    {
        public ReturnStudyScheduleCommandValidator() =>
            RuleFor(x => x.Reason).NotEmpty().WithMessage("اذكر سبب إعادة الجدول الزمني لتنفيذ المشروع إلى التخطيط")
                .MaximumLength(1000).WithMessage("السبب لا يتجاوز 1000 حرف");
    }
}
