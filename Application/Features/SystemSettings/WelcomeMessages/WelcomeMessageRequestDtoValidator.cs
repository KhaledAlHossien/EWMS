using Application.DTOs.Request.SystemSettings;
using Application.Features.SystemSettings.Workday;
using FluentValidation;

namespace Application.Features.SystemSettings.WelcomeMessages
{
    public class WelcomeMessageRequestDtoValidator : AbstractValidator<WelcomeMessageRequestDto>
    {
        public WelcomeMessageRequestDtoValidator()
        {
            RuleFor(x => x.Title)
                .MaximumLength(100).WithMessage("عنوان الرسالة لا يتجاوز 100 حرف");

            RuleFor(x => x.Message)
                .Must(m => !string.IsNullOrWhiteSpace(m)).WithMessage("نص الرسالة مطلوب")
                .MaximumLength(500).WithMessage("نص الرسالة لا يتجاوز 500 حرف");

            // الحقول الجديدة اختيارية (الواجهة القديمة لا ترسلها)، وإن أُرسلت فضمن القيم المعرّفة
            RuleFor(x => x.Period).IsInEnum().WithMessage("فترة الرسالة غير معروفة");
            RuleFor(x => x.Category).IsInEnum().WithMessage("تصنيف الرسالة غير معروف");
            RuleFor(x => x.Season).IsInEnum().WithMessage("موسم الرسالة غير معروف");
            RuleFor(x => x.DaysOfWeek)
                .InclusiveBetween(0, WorkdayCalendar.AllDays).When(x => x.DaysOfWeek.HasValue)
                .WithMessage("أيام الأسبوع غير صحيحة");
            RuleFor(x => x.Source)
                .MaximumLength(150).WithMessage("المصدر لا يتجاوز 150 حرفاً");
        }
    }
}
