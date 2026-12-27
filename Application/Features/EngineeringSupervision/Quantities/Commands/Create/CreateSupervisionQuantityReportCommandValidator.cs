using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Create
{
    public class CreateSupervisionQuantityReportCommandValidator : AbstractValidator<CreateSupervisionQuantityReportCommand>
    {
        public CreateSupervisionQuantityReportCommandValidator()
        {
            RuleFor(x => x.Dto.Kind).Must(v => v == null || SupervisionDocumentRules.QuantityKinds.Contains((SupervisionDocumentKind)v))
                .WithMessage("حدّد نوع المحضر: محضر حصر (5) أو الحصر الفعلي (42)");
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه المحضر");
            RuleFor(x => x.Dto).SetValidator(new SupervisionQuantityReportFormValidator());
        }
    }
}
