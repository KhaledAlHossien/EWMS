using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Decide
{
    /// <summary>
    /// البت في تظلم، أو التراجع عن القرار بسبب. القبول قرار يُسجَّل: ما يترتب عليه (إعادة تقييم أو إلغاء) خطوة يقوم بها أصحابها
    /// </summary>
    public class DecideSupervisionComplaintCommandHandler : IRequestHandler<DecideSupervisionComplaintCommand, SupervisionComplaintDto>
    {
        private readonly ISupervisionComplaintService _service;
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionComplaintSupport _support;
        private readonly SupervisionKit _kit;

        public DecideSupervisionComplaintCommandHandler(ISupervisionComplaintService service, SupervisionTenderNotices notices, SupervisionComplaintSupport support, SupervisionKit kit)
        {
            _service = service;
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionComplaintDto> Handle(DecideSupervisionComplaintCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (now, note, decision) = (DateTime.Now, request.Dto.Note!.Trim(), (SupervisionComplaintDecision)request.Dto.Decision);
            if (decision == SupervisionComplaintDecision.Pending)
            {
                var decided = await _support.LoadOpenAsync(request.Id, viewer);
                if (decided.Decision == SupervisionComplaintDecision.Pending) throw new InvalidOperationException("لم يُبتّ في التظلم بعد");
                var undone = SupervisionRules.Name(decided.Decision);
                (decided.Decision, decided.DecisionNote, decided.DecidedAt, decided.DecidedByUserId) = (decision, null, null, null);
                decided.Tender.UpdatedAt = now;
                await _service.UpdateAsync(decided, request.Dto.RowVersion);
                await _support.LogAsync(decided, SupervisionLogAction.StatusChanged, "تراجع عن قرار", $"كان: {undone}\nالسبب: {note}");
                return await _support.DetailAsync(decided.Id, viewer);
            }

            var complaint = await _support.LoadPendingAsync(request.Id, viewer);
            var day = request.Dto.DecidedAt!.Value.Date;
            if (day < complaint.FiledAt.Date) throw new InvalidOperationException($"تاريخ القرار قبل تاريخ التظلم ({complaint.FiledAt:yyyy/MM/dd})");
            (complaint.Decision, complaint.DecisionNote, complaint.DecidedAt, complaint.DecidedByUserId) = (decision, note, day, viewer.Id);
            await _service.UpdateAsync(complaint, request.Dto.RowVersion);
            await _support.LogAsync(complaint, SupervisionLogAction.StatusChanged, "بتّ في", $"القرار: {SupervisionRules.Name(decision)}\n{note}");
            await _notices.ProgressAsync(complaint.Tender, [viewer.Id], "بُتّ في تظلم", $"{complaint.Contractor.Name}: {SupervisionRules.Name(decision)}", now);
            return await _support.DetailAsync(complaint.Id, viewer);
        }
    }
}
