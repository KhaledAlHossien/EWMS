using FluentValidation;

namespace Application.Features.EngineeringSupervision.Projects.Commands.Create
{
    public class CreateSupervisionProjectCommandValidator : AbstractValidator<CreateSupervisionProjectCommand>
    {
        public CreateSupervisionProjectCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionProjectFormValidator());
            RuleFor(x => x.Dto).SetValidator(new SupervisionProjectIdentityValidator()).When(x => x.Dto.StudyProjectId == null);
        }
    }
}
