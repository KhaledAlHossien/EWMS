using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.OpenFinancial
{
    /// <summary>انتهت مهلة الاعتراض على النتيجة الفنية ولا تظلم ينتظر: يُفتح المالي للناجحين</summary>
    public class OpenSupervisionTenderFinancialCommandHandler : IRequestHandler<OpenSupervisionTenderFinancialCommand, SupervisionTenderDto>
    {
        private readonly ISupervisionTenderService _service;
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public OpenSupervisionTenderFinancialCommandHandler(ISupervisionTenderService service, SupervisionTenderNotices notices, SupervisionTenderSupport support,
            SupervisionKit kit)
        {
            _service = service;
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(OpenSupervisionTenderFinancialCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var now = DateTime.Now;
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionTenderRules.Ensure(tender, SupervisionTenderStatus.ObjectionPeriod, "يُفتح المالي");
            if (now.Date <= tender.ObjectionEndsOn) throw new InvalidOperationException($"مهلة الاعتراض حتى نهاية {tender.ObjectionEndsOn:yyyy/MM/dd} — يُفتح المالي بعدها");
            if (await _service.CountPendingComplaintsAsync(tender.Id) is > 0 and var pending)
                throw new InvalidOperationException($"تظلمات لم يُبتّ فيها: {pending} — يُفتح المالي بعد البت فيها");
            tender.Status = SupervisionTenderStatus.FinancialOpening;
            var dto = await _support.SaveAsync(tender, request.Dto.RowVersion, viewer, SupervisionLogAction.StatusChanged, "فتح المالي في");
            await _notices.FinancialAsync(tender, [viewer.Id], now);
            return dto;
        }
    }
}
