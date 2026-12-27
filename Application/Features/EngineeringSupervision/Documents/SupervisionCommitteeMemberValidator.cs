using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Documents
{
    public class SupervisionCommitteeMemberValidator : AbstractValidator<SupervisionCommitteeMemberFormDto>
    {
        public SupervisionCommitteeMemberValidator()
        {
            RuleFor(x => x.Name).Must((x, v) => x.UserId is > 0 || !string.IsNullOrWhiteSpace(v)).WithMessage("اختر موظفاً أو اكتب الاسم")
                .MaximumLength(150).WithMessage("الاسم بحد أقصى 150 حرفاً");
            RuleFor(x => x.Role).Must(v => Enum.IsDefined((SupervisionCommitteeRole)v)).WithMessage("حدّد دوره: رئيس اللجنة أو عضو");
            RuleFor(x => x.JobTitle).MaximumLength(150).WithMessage("الصفة الوظيفية بحد أقصى 150 حرفاً");
        }
    }
}
