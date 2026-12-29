using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Guarantees.Commands.Update
{
    /// <summary>تصحيح تأمين محجوز أو تمديده: تاريخ انتهاء جديد يعيد تنبيهيه من جديد</summary>
    public class UpdateSupervisionGuaranteeCommandHandler : IRequestHandler<UpdateSupervisionGuaranteeCommand, SupervisionGuaranteeDto>
    {
        private readonly ISupervisionGuaranteeService _service;
        private readonly SupervisionGuaranteeSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionGuaranteeCommandHandler(ISupervisionGuaranteeService service, SupervisionGuaranteeSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionGuaranteeDto> Handle(UpdateSupervisionGuaranteeCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var guarantee = await _support.LoadHeldAsync(request.Id, viewer);
            var before = await _support.DetailAsync(guarantee.Id, viewer);

            SupervisionGuaranteeSupport.Apply(request.Dto, guarantee);
            SupervisionGuaranteeSupport.EnsureKind(guarantee);
            if (guarantee.ExpiryDate != before.ExpiryDate)
            {
                guarantee.FirstAlertAt = null;
                guarantee.SecondAlertAt = null;
            }
            guarantee.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(guarantee, request.Dto.RowVersion);

            var after = await _support.DetailAsync(guarantee.Id, viewer);
            var changes = new SupervisionChanges()
                .Add("النوع", before.KindName, after.KindName)
                .Add("الشكل", before.FormName, after.FormName)
                .Add("الرقم", before.Number, after.Number)
                .Add("المصرف", before.BankName, after.BankName)
                .Add("المبلغ", (decimal?)before.Amount, after.Amount)
                .Add("العملة", before.CurrencyName, after.CurrencyName)
                .Add("الإصدار", (DateTime?)before.IssueDate, after.IssueDate)
                .Add("الانتهاء", before.ExpiryDate, after.ExpiryDate);
            if (changes.Any)
                await _kit.LogAsync(SupervisionGuaranteeSupport.ProjectOf(guarantee), SupervisionEntityType.Guarantee, guarantee.Id, SupervisionLogAction.Edited,
                    $"عدّل {SupervisionGuaranteeSupport.Label(guarantee)}", changes.Text);
            return after;
        }
    }
}
