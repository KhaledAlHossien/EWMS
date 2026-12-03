using Application.DTOs.Request;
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
        }
    }
}
