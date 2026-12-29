using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Commands.Create
{
    /// <summary>سطر في سجل الاستلام: مقاول يجوز التعاقد معه، وعرض واحد لكل مقاول، ضمن مدة التقديم. رقمه بترتيب وصوله إلى السجل</summary>
    public class CreateSupervisionBidCommandHandler : IRequestHandler<CreateSupervisionBidCommand, SupervisionBidDto>
    {
        private readonly ISupervisionBidService _service;
        private readonly ISupervisionContractorService _contractors;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionBidSupport _support;
        private readonly ISupervisionRetry _retry;
        private readonly SupervisionKit _kit;

        public CreateSupervisionBidCommandHandler(ISupervisionBidService service, ISupervisionContractorService contractors, SupervisionTenderSupport tenders,
            SupervisionBidSupport support, ISupervisionRetry retry, SupervisionKit kit)
        {
            _service = service;
            _contractors = contractors;
            _tenders = tenders;
            _support = support;
            _retry = retry;
            _kit = kit;
        }

        public Task<SupervisionBidDto> Handle(CreateSupervisionBidCommand request, CancellationToken ct) =>
            _retry.RunAsync(() => CreateAsync(request.Dto), ct);

        private async Task<SupervisionBidDto> CreateAsync(SupervisionBidFormDto dto)
        {
            var viewer = await _kit.ViewerAsync();
            var now = DateTime.Now;
            var tender = await _tenders.LoadOpenAsync(dto.TenderId, viewer);
            var receivedAt = dto.ReceivedAt is DateTime at ? SupervisionRules.Local(at) : now;
            if (SupervisionTenderRules.ReceiveProblem(tender, receivedAt, now) is string problem) throw new InvalidOperationException(problem);
            SupervisionBidSupport.EnsureOnly(tender, dto.ContractorId, exceptBidId: 0);
            var contractor = await _contractors.GetByIdAsync(dto.ContractorId) ?? throw new KeyNotFoundException("المقاول غير موجود في السجل");
            SupervisionRules.EnsureEligible(contractor, now.Date);

            var bid = new SupervisionBid
            {
                TenderId = tender.Id,
                Tender = tender,
                ContractorId = contractor.Id,
                Contractor = contractor,
                Sequence = await _service.NextSequenceAsync(tender.Id),
                ReceivedAt = receivedAt,
                DeliveredBy = SupervisionRules.Clean(dto.DeliveredBy),
                Notes = SupervisionRules.Clean(dto.Notes),
                Status = SupervisionBidStatus.Received,
                ReceivedByUserId = viewer.Id,
                CreatedAt = now
            };
            tender.UpdatedAt = now;
            await _service.AddAsync(bid);
            await _support.LogAsync(bid, SupervisionLogAction.Created, "سجّل استلام", $"رقمه في السجل: {bid.Sequence}\nوقت الاستلام: {receivedAt:yyyy/MM/dd HH:mm}");
            return await _support.DetailAsync(tender.Id, bid.Id, viewer);
        }
    }
}
