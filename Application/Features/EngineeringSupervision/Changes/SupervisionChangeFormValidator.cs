using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Changes
{
    public class SupervisionChangeFormValidator : AbstractValidator<SupervisionContractChangeFormDto>
    {
        public SupervisionChangeFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.RequestedBy).Must(v => Enum.IsDefined((SupervisionChangeRequester)v)).WithMessage("اختر جهة طلب التغيير: الجهة المالكة، أو المقاول، أو جهاز الإشراف");
            RuleFor(x => x.Reason).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("سبب التغيير مطلوب")
                .MaximumLength(2000).WithMessage("سبب التغيير بحد أقصى 2000 حرف");
            Include(new SupervisionChangeEffectValidator());
        }
    }
}
