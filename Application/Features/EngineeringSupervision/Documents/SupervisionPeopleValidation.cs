using Application.DTOs.Request.EngineeringSupervision;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>قاعدة قائمة من على الوثيقة، مشتركة بين كل الأنواع</summary>
    public static class SupervisionPeopleValidation
    {
        public static void MustBeValidPeople<T>(this IRuleBuilder<T, List<SupervisionPersonFormDto>?> rule) =>
            rule.MustBeValidItems(new SupervisionPersonValidator(), "الاسم", "الأسماء على الوثيقة", SupervisionDocumentRules.MaxPeople);
    }
}
