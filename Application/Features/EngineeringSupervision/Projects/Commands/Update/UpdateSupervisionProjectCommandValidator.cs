using FluentValidation;

namespace Application.Features.EngineeringSupervision.Projects.Commands.Update
{
    /// <summary>هوية مشروع بلا دراسة يفحصها المعالج (يُعرف من السجل المحفوظ لا من النموذج)</summary>
    public class UpdateSupervisionProjectCommandValidator : AbstractValidator<UpdateSupervisionProjectCommand>
    {
        public UpdateSupervisionProjectCommandValidator()
        {
            RuleFor(x => x.Dto).SetValidator(new SupervisionProjectFormValidator());
        }
    }
}
