using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>رأس الوثيقة المشترك بين نماذجها (يُضمَّن بـ Include)</summary>
    public class SupervisionDocumentHeaderValidator : AbstractValidator<ISupervisionDocumentForm>
    {
        public SupervisionDocumentHeaderValidator()
        {
            RuleFor(x => x.Source).Must(v => Enum.IsDefined((SupervisionDocumentSource)v)).WithMessage(SupervisionDocumentRules.SourceMissing);
            RuleFor(x => x.PaperNumber).MaximumLength(50).WithMessage("رقم الورقة بحد أقصى 50 حرفاً");
            RuleFor(x => x.DocumentDate).Must(v => v != default).WithMessage("تاريخ الوثيقة مطلوب")
                .Must(v => v.Date <= DateTime.Today).WithMessage("تاريخ الوثيقة لا يكون في المستقبل");
            RuleFor(x => x.Summary).MaximumLength(2000).WithMessage("الملخص بحد أقصى 2000 حرف");
            RuleFor(x => x.People).MustBeValidPeople();
        }
    }
}
