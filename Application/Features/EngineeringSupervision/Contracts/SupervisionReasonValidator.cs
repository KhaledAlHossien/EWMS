using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Contracts
{
    /// <summary>سبب إلزامي (إعادة عقد إلى الإعداد أو إلغاؤه أو فسخه)</summary>
    public class SupervisionReasonValidator : AbstractValidator<SupervisionReasonDto>
    {
        public SupervisionReasonValidator()
        {
            RuleFor(x => x.Reason).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("السبب مطلوب")
                .MaximumLength(1000).WithMessage("السبب بحد أقصى 1000 حرف");
        }
    }
}
