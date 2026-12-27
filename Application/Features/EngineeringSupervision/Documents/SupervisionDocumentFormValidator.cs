using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>ما لا يختلف بين الأنواع؛ وما يلزم كل نوع في SupervisionDocumentRules.FormProblem (النوع في التعديل من السجل لا من النموذج)</summary>
    public class SupervisionDocumentFormValidator : AbstractValidator<SupervisionDocumentFormDto>
    {
        public SupervisionDocumentFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.Members).MustBeValidItems(new SupervisionCommitteeMemberValidator(), "العضو", "أعضاء اللجنة", SupervisionDocumentRules.MaxMembers);
        }
    }
}
