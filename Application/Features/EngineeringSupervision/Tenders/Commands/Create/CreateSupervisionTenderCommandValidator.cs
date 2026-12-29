using FluentValidation;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Create
{
    public class CreateSupervisionTenderCommandValidator : AbstractValidator<CreateSupervisionTenderCommand>
    {
        public CreateSupervisionTenderCommandValidator()
        {
            RuleFor(x => x.Dto.ProjectId).GreaterThan(0).WithMessage("حدد مشروع الإشراف");
            RuleFor(x => x.Dto).SetValidator(new SupervisionTenderFormValidator());
        }
    }
}
