using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Evaluations
{
    public class SupervisionEvaluationFormValidator : AbstractValidator<SupervisionEvaluationFormDto>
    {
        public SupervisionEvaluationFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.SiteEngineerName).MaximumLength(150).WithMessage("اسم مهندس الموقع بحد أقصى 150 حرفاً");
            RuleFor(x => x.SupervisingEngineerName).MaximumLength(150).WithMessage("اسم المهندس المشرف بحد أقصى 150 حرفاً");
            RuleFor(x => x.Recommendation).Must(v => Enum.IsDefined((SupervisionEvaluationRecommendation)v)).WithMessage("اختر التوصية بشأن التعاقد مع المقاول");
            RuleFor(x => x.Scores).MustBeValidItems(new SupervisionEvaluationScoreValidator(), max: 200);
        }
    }
}
