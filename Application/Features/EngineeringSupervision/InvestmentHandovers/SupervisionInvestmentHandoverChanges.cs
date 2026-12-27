using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers
{
    /// <summary>ما تغيّر في محضر تسليم للاستثمار لسجل النشاط</summary>
    public static class SupervisionInvestmentHandoverChanges
    {
        public static SupervisionChanges Between(SupervisionInvestmentHandoverDto before, SupervisionInvestmentHandoverDto after) =>
            SupervisionDocumentChanges.Between(before.Document, after.Document)
                .Add("التسليم", Type(before), Type(after))
                .AddLong("الأعمال المسلَّمة", before.Works, after.Works)
                .AddLong("الملاحظات والحالة", before.Condition, after.Condition)
                .Add("المسلّم", Person(before.DelivererName, before.DelivererTitle), Person(after.DelivererName, after.DelivererTitle))
                .Add("المستلم", Person(before.ReceiverName, before.ReceiverTitle), Person(after.ReceiverName, after.ReceiverTitle));

        private static string Type(SupervisionInvestmentHandoverDto dto) => dto.IsFinal ? "نهائي" : "مرحلي";

        private static string? Person(string? name, string? title) => title == null ? name : $"{name} ({title})";
    }
}
