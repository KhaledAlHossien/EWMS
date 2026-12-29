using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.WinnerWithdrew
{
    /// <summary>اعتذر الفائز أو لم يستكمل التعاقد في مهلته: يُستبعد، وتعود العملية إلى ما قبل الترسية لتُرسى على غيره</summary>
    public class RecordSupervisionTenderWinnerWithdrawalCommandHandler : IRequestHandler<RecordSupervisionTenderWinnerWithdrawalCommand, SupervisionTenderDto>
    {
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public RecordSupervisionTenderWinnerWithdrawalCommandHandler(SupervisionTenderNotices notices, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(RecordSupervisionTenderWinnerWithdrawalCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionTenderRules.Ensure(tender, SupervisionTenderStatus.Awarded, "يُسجَّل انسحاب الفائز");
            await _support.EnsureNothingInSigningAsync(tender.Id);
            await _support.EnsureNoContractAsync(tender.Id, "تسجيل انسحاب الفائز");
            var (now, reason) = (DateTime.Now, request.Dto.Reason.Trim());
            var winner = tender.Bids.First(b => b.Status == SupervisionBidStatus.Awarded);
            (winner.Status, winner.ExclusionReason, winner.UpdatedAt) = (SupervisionBidStatus.Withdrawn, SupervisionItemRules.Short(reason, 500), now);
            SupervisionTenderRules.Unaward(tender);
            var dto = await _support.SaveAsync(tender, request.Dto.RowVersion, viewer, SupervisionLogAction.StatusChanged, "سجّل انسحاب الفائز في",
                $"الفائز: {winner.Contractor.Name}\nالسبب: {reason}");
            HashSet<int> told = [viewer.Id];
            await _notices.StepAsync(tender, told, "انسحب الفائز بعملية تعاقد", $"{winner.Contractor.Name}: {reason} — تُرسى على غيره أو يُعلن فشلها، ويُقرَّر أمر تأمينه الأولي", now,
                SupervisionPermissions.CreateTenderAward, SupervisionPermissions.DecideGuarantee, SupervisionPermissions.CloseTender);
            await _notices.ProgressAsync(tender, told, "انسحب الفائز بعملية تعاقد", $"{winner.Contractor.Name}: {reason}", now);
            return dto;
        }
    }
}
