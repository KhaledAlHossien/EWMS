using System.Linq.Expressions;
using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using FluentValidation;

namespace Application.Features.EngineeringSupervision.Materials
{
    public class SupervisionMaterialReportFormValidator : AbstractValidator<SupervisionMaterialReportFormDto>
    {
        public SupervisionMaterialReportFormValidator()
        {
            Include(new SupervisionDocumentHeaderValidator());
            RuleFor(x => x.WarehouseName).MaximumLength(150).WithMessage("اسم المستودع بحد أقصى 150 حرفاً");
            RuleFor(x => x.ReceivedByName).MaximumLength(150).WithMessage("مستلم المواد بحد أقصى 150 حرفاً");
            RuleFor(x => x.WithdrawalReportNumber).MaximumLength(50).WithMessage("رقم تقرير المواد المسحوبة بحد أقصى 50 حرفاً");
            RuleFor(x => x.ControlReportNumber).MaximumLength(50).WithMessage("رقم تقرير لجنة الرقابة بحد أقصى 50 حرفاً");
            NotInFuture(x => x.ReceivedDate, "تاريخ الاستلام");
            NotInFuture(x => x.WithdrawalReportDate, "تاريخ تقرير المواد المسحوبة");
            NotInFuture(x => x.ControlReportDate, "تاريخ تقرير لجنة الرقابة");
            RuleFor(x => x.Lines).MustBeValidItems(new SupervisionMaterialLineValidator(), "المادة", "المواد");
        }

        private void NotInFuture(Expression<Func<SupervisionMaterialReportFormDto, DateTime?>> field, string label) =>
            RuleFor(field).Must(v => v == null || v.Value.Date <= DateTime.Today).WithMessage($"{label} لا يكون في المستقبل");
    }
}
