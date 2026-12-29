using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.SetSecretValue
{
    /// <summary>السعر السري يُحدَّد قبل فتح أول سعر، ولا يُكتب رقمه في السجل</summary>
    public class SetSupervisionTenderSecretValueCommandHandler : IRequestHandler<SetSupervisionTenderSecretValueCommand, SupervisionTenderDto>
    {
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public SetSupervisionTenderSecretValueCommandHandler(SupervisionTenderSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(SetSupervisionTenderSecretValueCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            if (SupervisionTenderRules.IsClosed(tender.Status)) throw new InvalidOperationException($"عملية التعاقد {SupervisionRules.Name(tender.Status)} — لا يُغيَّر سعرها السري");
            if (tender.Bids.Any(b => b.Price != null)) throw new InvalidOperationException("أُدخلت أسعار العروض — لا يُحدَّد السعر السري بعد معرفتها");
            tender.SecretValue = request.Dto.Value;
            return await _support.SaveAsync(tender, request.Dto.RowVersion, viewer, SupervisionLogAction.Edited, request.Dto.Value == null ? "مسح السعر السري من" : "حدّد السعر السري في");
        }
    }
}
