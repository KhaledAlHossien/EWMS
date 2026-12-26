using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.ExecutingBranches
{
    public class SupervisionExecutingBranchFormValidator : AbstractValidator<SupervisionExecutingBranchFormDto>
    {
        public SupervisionExecutingBranchFormValidator()
        {
            RuleFor(x => x.Name).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("اسم الفرع التنفيذي مطلوب")
                .MaximumLength(100).WithMessage("اسم الفرع التنفيذي بحد أقصى 100 حرف");
        }
    }
}
