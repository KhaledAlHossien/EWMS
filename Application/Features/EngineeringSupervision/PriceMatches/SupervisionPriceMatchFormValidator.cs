using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.PriceMatches
{
    public class SupervisionPriceMatchFormValidator : AbstractValidator<SupervisionPriceMatchFormDto>
    {
        public SupervisionPriceMatchFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.StatementsCount).InclusiveBetween(0, 1000).WithMessage("عدد الكشوف المالية من 0 إلى 1000");
            RuleFor(x => x.FinalStatementNumber).MaximumLength(50).WithMessage("رقم الكشف المالي النهائي بحد أقصى 50 حرفاً");
            RuleFor(x => x.FinalStatementDate).Must(d => d == null || d.Value.Date <= DateTime.Today).WithMessage("تاريخ الكشف النهائي لا يكون في المستقبل");
            RuleFor(x => x.Lines).MustBeValidItems(new SupervisionPriceMatchLineValidator());
        }
    }
}
