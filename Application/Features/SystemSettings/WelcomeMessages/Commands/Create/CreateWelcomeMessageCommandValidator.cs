using FluentValidation;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Create
{
    public class CreateWelcomeMessageCommandValidator : AbstractValidator<CreateWelcomeMessageCommand>
    {
        public CreateWelcomeMessageCommandValidator() =>
            RuleFor(x => x.Dto).SetValidator(new WelcomeMessageRequestDtoValidator());
    }
}
