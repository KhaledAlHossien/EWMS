using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Materials.Commands.Create
{
    public class CreateSupervisionMaterialReportCommandValidator : AbstractValidator<CreateSupervisionMaterialReportCommand>
    {
        public CreateSupervisionMaterialReportCommandValidator()
        {
            RuleFor(x => x.Dto.Kind).Must(v => v == null || SupervisionDocumentRules.MaterialKinds.Contains((SupervisionDocumentKind)v))
                .WithMessage("حدّد نوع التقرير: دوري (7) أو مطابقة الاستلام (44)");
            RuleFor(x => x.Dto.ContractId).GreaterThan(0).WithMessage("اختر العقد الذي يخصه التقرير");
            RuleFor(x => x.Dto).SetValidator(new SupervisionMaterialReportFormValidator());
        }
    }
}
