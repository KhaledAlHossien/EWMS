using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Visits
{
    public class SupervisionVisitFormValidator : AbstractValidator<SupervisionVisitFormDto>
    {
        public SupervisionVisitFormValidator()
        {
            RuleFor(x => x.VisitType).Must(v => Enum.IsDefined((SupervisionVisitType)v)).WithMessage("حدّد نوع الزيارة: دورية أو نهائية أو طارئة");
            RuleFor(x => x.Source).Must(v => Enum.IsDefined((SupervisionDocumentSource)v)).WithMessage(SupervisionDocumentRules.SourceMissing);
            RuleFor(x => x.PlannedAt).Must(v => v != default).WithMessage("موعد الزيارة مطلوب بالتاريخ والوقت")
                .Must(v => v <= DateTime.Today.AddYears(1)).WithMessage("موعد الزيارة بعد أكثر من سنة — راجعه");
            RuleFor(x => x.PaperNumber).MaximumLength(50).WithMessage("رقم الورقة بحد أقصى 50 حرفاً");
            RuleFor(x => x.Summary).MaximumLength(2000).WithMessage("الغرض من الزيارة بحد أقصى 2000 حرف");
            RuleFor(x => x.People).MustBeValidPeople();
        }
    }
}
