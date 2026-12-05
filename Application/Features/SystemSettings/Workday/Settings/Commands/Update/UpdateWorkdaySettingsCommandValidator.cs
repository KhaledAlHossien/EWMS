using FluentValidation;

namespace Application.Features.SystemSettings.Workday.Settings.Commands.Update
{
    public class UpdateWorkdaySettingsCommandValidator : AbstractValidator<UpdateWorkdaySettingsCommand>
    {
        public UpdateWorkdaySettingsCommandValidator() =>
            RuleFor(x => x.Dto).SetValidator(new WorkdaySettingsRequestDtoValidator());
    }
}
