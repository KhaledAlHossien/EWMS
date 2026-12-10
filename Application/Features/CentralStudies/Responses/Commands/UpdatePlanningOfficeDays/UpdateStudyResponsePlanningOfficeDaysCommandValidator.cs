using FluentValidation;

namespace Application.Features.CentralStudies.Responses.Commands.UpdatePlanningOfficeDays
{
    public class UpdateStudyResponsePlanningOfficeDaysCommandValidator : AbstractValidator<UpdateStudyResponsePlanningOfficeDaysCommand>
    {
        public UpdateStudyResponsePlanningOfficeDaysCommandValidator() =>
            RuleFor(x => x.Dto.PlanningOfficeDays).InclusiveBetween(1, 3650).When(x => x.Dto.PlanningOfficeDays != null)
                .WithMessage("مدة مكتب التخطيط بين 1 و3650 يوماً");
    }
}
