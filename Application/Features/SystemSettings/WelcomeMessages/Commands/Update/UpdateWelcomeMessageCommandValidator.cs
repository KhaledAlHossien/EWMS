using FluentValidation;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Update
{
    public class UpdateWelcomeMessageCommandValidator : AbstractValidator<UpdateWelcomeMessageCommand>
    {
        public UpdateWelcomeMessageCommandValidator() =>
            RuleFor(x => x.Dto).SetValidator(new WelcomeMessageRequestDtoValidator());
    }
}
