using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.TenderSessions
{
    public class SupervisionTenderSessionFormValidator : AbstractValidator<SupervisionTenderSessionFormDto>
    {
        public SupervisionTenderSessionFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.HeldAt).Must(v => v != default).WithMessage("وقت الجلسة مطلوب بالتاريخ والساعة");
            RuleFor(x => x.Place).MaximumLength(200).WithMessage("مكان الجلسة بحد أقصى 200 حرف");
            RuleFor(x => x.ObserverName).MaximumLength(150).WithMessage("اسم المراقب بحد أقصى 150 حرفاً");
            RuleFor(x => x.Members).MustBeValidItems(new SupervisionCommitteeMemberValidator(), "المتمم", "المتممون", SupervisionDocumentRules.MaxMembers);
        }
    }
}
