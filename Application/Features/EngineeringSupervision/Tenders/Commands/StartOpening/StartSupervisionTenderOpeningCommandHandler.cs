using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.StartOpening
{
    /// <summary>انتهى التقديم وتُفتح المغلفات: لا عرض يُسجَّل بعدها. المباشر يُفتح ماليه، وغيره وثائقه</summary>
    public class StartSupervisionTenderOpeningCommandHandler : IRequestHandler<StartSupervisionTenderOpeningCommand, SupervisionTenderDto>
    {
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public StartSupervisionTenderOpeningCommandHandler(SupervisionTenderNotices notices, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(StartSupervisionTenderOpeningCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var now = DateTime.Now;
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            if (SupervisionTenderRules.OpeningProblem(tender, now) is string problem) throw new InvalidOperationException(problem);
            tender.Status = SupervisionTenderRules.FirstOpening(tender.Path);
            var bids = tender.Bids.Count(b => b.Status == SupervisionBidStatus.Received);
            var dto = await _support.SaveAsync(tender, request.Dto.RowVersion, viewer, SupervisionLogAction.StatusChanged, "بدأ فتح عروض", $"العروض: {bids}");
            if (tender.Status == SupervisionTenderStatus.FinancialOpening) await _notices.FinancialAsync(tender, [viewer.Id], now);
            else await _notices.StepAsync(tender, [viewer.Id], "بدأ فتح عروض عملية تعاقد", $"العروض: {bids} — تُقيَّم الوثائق ثم يُكتب محضر الجلسة", now,
                SupervisionPermissions.EvaluateBid, SupervisionPermissions.CreateTenderSession);
            return dto;
        }
    }
}
