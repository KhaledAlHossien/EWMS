using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Create
{
    public class CreateSupervisionDocumentCommandValidator : AbstractValidator<CreateSupervisionDocumentCommand>
    {
        public CreateSupervisionDocumentCommandValidator()
        {
            RuleFor(x => x.Dto.ProjectId).GreaterThan(0).WithMessage("اختر مشروع الإشراف")
                .When(x => !SupervisionDocumentRules.IsOpeningCommittee((SupervisionDocumentKind)x.Dto.Kind) && !SupervisionDocumentRules.NeedsTender((SupervisionDocumentKind)x.Dto.Kind));
            RuleFor(x => x.Dto.TenderId).Must(v => v is > 0).WithMessage("اختر عملية التعاقد")
                .When(x => SupervisionDocumentRules.NeedsTender((SupervisionDocumentKind)x.Dto.Kind));
            RuleFor(x => x.Dto.Kind).Must(v => Enum.IsDefined((SupervisionDocumentKind)v)).WithMessage("اختر نوع الوثيقة")
                .Must(v => !Enum.IsDefined((SupervisionDocumentKind)v) || SupervisionDocumentRules.IsGeneral((SupervisionDocumentKind)v))
                .WithMessage("هذا النوع له صفحته: الزيارات والكميات والمواد ومحاضر الاستلام والغرامات والتقييمات تُضاف من صفحاتها");
            RuleFor(x => x.Dto).SetValidator(new SupervisionDocumentFormValidator());
        }
    }
}
