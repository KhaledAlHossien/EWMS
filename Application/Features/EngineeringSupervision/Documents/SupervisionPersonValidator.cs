using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>من على الوثيقة: موظف أو اسم مكتوب (الموظف يفحصه SupervisionDocumentSupport)</summary>
    public class SupervisionPersonValidator : AbstractValidator<SupervisionPersonFormDto>
    {
        public SupervisionPersonValidator()
        {
            RuleFor(x => x.Name).Must((x, v) => x.UserId is > 0 || !string.IsNullOrWhiteSpace(v)).WithMessage("اختر موظفاً أو اكتب الاسم")
                .MaximumLength(150).WithMessage("الاسم بحد أقصى 150 حرفاً");
            RuleFor(x => x.Title).MaximumLength(150).WithMessage("الصفة بحد أقصى 150 حرفاً");
        }
    }
}
