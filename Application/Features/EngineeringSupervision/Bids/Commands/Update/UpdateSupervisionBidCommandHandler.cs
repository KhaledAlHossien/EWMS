using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Update
{
    /// <summary>تصحيح سطر في سجل الاستلام قبل بدء الفتح؛ ومقاوله يتغير ما دام بلا تأمين ولا مرفقات (تخصه هو)</summary>
    public class UpdateSupervisionBidCommandHandler : IRequestHandler<UpdateSupervisionBidCommand, SupervisionBidDto>
    {
        private readonly ISupervisionBidService _service;
        private readonly ISupervisionContractorService _contractors;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionBidSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionBidCommandHandler(ISupervisionBidService service, ISupervisionContractorService contractors, SupervisionTenderSupport tenders,
            SupervisionBidSupport support, SupervisionKit kit)
        {
            _service = service;
            _contractors = contractors;
            _tenders = tenders;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionBidDto> Handle(UpdateSupervisionBidCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (dto, now) = (request.Dto, DateTime.Now);
            var bid = await _support.LoadOpenAsync(request.Id, viewer);
            var receivedAt = dto.ReceivedAt is DateTime at ? SupervisionRules.Local(at) : bid.ReceivedAt;
            if (SupervisionTenderRules.ReceiveProblem(bid.Tender, receivedAt, now) is string problem) throw new InvalidOperationException(problem);
            if (bid.Status != SupervisionBidStatus.Received) throw new InvalidOperationException($"العرض {SupervisionRules.Name(bid.Status)} — لا يُعدَّل");

            var changes = new SupervisionChanges();
            if (dto.ContractorId != bid.ContractorId)
            {
                if (await _service.HasContentAsync(bid.Id)) throw new InvalidOperationException("للعرض تأمين أو مرفقات — لا يُنقل إلى مقاول آخر. احذفها أو سجّل عرضاً جديداً");
                SupervisionBidSupport.EnsureOnly(await _tenders.LoadAsync(bid.TenderId, viewer), dto.ContractorId, bid.Id);
                var contractor = await _contractors.GetByIdAsync(dto.ContractorId) ?? throw new KeyNotFoundException("المقاول غير موجود في السجل");
                SupervisionRules.EnsureEligible(contractor, now.Date);
                changes.Add("المقاول", bid.Contractor.Name, contractor.Name);
                (bid.ContractorId, bid.Contractor) = (contractor.Id, contractor);
            }
            changes.Add("وقت الاستلام", bid.ReceivedAt.ToString("yyyy/MM/dd HH:mm"), receivedAt.ToString("yyyy/MM/dd HH:mm"))
                .Add("سلّمه", bid.DeliveredBy, SupervisionRules.Clean(dto.DeliveredBy))
                .AddLong("الملاحظات", bid.Notes, SupervisionRules.Clean(dto.Notes));
            (bid.ReceivedAt, bid.DeliveredBy, bid.Notes) = (receivedAt, SupervisionRules.Clean(dto.DeliveredBy), SupervisionRules.Clean(dto.Notes));
            if (!changes.Any) return await _support.DetailAsync(bid.TenderId, bid.Id, viewer);
            return await _support.SaveAsync(bid, dto.RowVersion, viewer, SupervisionLogAction.Edited, "عدّل", changes.Text);
        }
    }
}
