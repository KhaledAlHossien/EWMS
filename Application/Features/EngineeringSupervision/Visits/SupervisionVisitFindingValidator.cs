using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits
{
    public class SupervisionVisitFindingValidator : AbstractValidator<SupervisionVisitFindingFormDto>
    {
        public SupervisionVisitFindingValidator()
        {
            RuleFor(x => x.Description).NotEmpty().WithMessage("اكتب نص الملاحظة").MaximumLength(1000).WithMessage("نصها بحد أقصى 1000 حرف");
            RuleFor(x => x.Location).MaximumLength(300).WithMessage("موقعها بحد أقصى 300 حرف");
            RuleFor(x => x.Priority).Must(v => Enum.IsDefined((SupervisionFindingPriority)v)).WithMessage("حدّد أولويتها: عاجلة أو عادية");
            RuleFor(x => x.CorrectiveAction).MaximumLength(1000).WithMessage("الإجراء التصحيحي بحد أقصى 1000 حرف");
            RuleFor(x => x.ResponsibleParty).MaximumLength(200).WithMessage("المسؤول بحد أقصى 200 حرف");
        }
    }
}
