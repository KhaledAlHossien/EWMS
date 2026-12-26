using FluentValidation;

namespace Application.Features.CentralStudies.Tasks.Commands.ChangeEndDate
{
    public class ChangeStudyTaskEndDateCommandValidator : AbstractValidator<ChangeStudyTaskEndDateCommand>
    {
        public ChangeStudyTaskEndDateCommandValidator()
        {
            RuleFor(x => x.Dto.EndDate).NotEmpty().WithName("endDate").WithMessage("تاريخ النهاية الجديد مطلوب");
            RuleFor(x => x.Dto.Reason).NotEmpty().WithName("reason").WithMessage("اذكر سبب تعديل تاريخ النهاية")
                .MaximumLength(StudyEndDateRules.MaxReason).WithMessage("السبب لا يتجاوز 500 حرف");
        }
    }
}
