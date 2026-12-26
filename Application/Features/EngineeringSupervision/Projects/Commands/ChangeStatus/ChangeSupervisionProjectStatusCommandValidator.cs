using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus
{
    public class ChangeSupervisionProjectStatusCommandValidator : AbstractValidator<ChangeSupervisionProjectStatusCommand>
    {
        public ChangeSupervisionProjectStatusCommandValidator()
        {
            RuleFor(x => x.Dto.Status).Must(v => Enum.IsDefined((SupervisionProjectStatus)v)).WithMessage("اختر الحالة: جارٍ أو معلّق أو مكتمل أو ملغى");
            RuleFor(x => x.Dto.Reason).MaximumLength(1000).WithMessage("السبب بحد أقصى 1000 حرف");
        }
    }
}
