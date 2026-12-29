using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Create
{
    /// <summary>تظلم مقاول قدّم عرضاً في العملية، ولو انتهى أمرها؛ ويُخبَر به من يبتّ فيه</summary>
    public class CreateSupervisionComplaintCommandHandler : IRequestHandler<CreateSupervisionComplaintCommand, SupervisionComplaintDto>
    {
        private readonly ISupervisionComplaintService _service;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionComplaintSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionComplaintCommandHandler(ISupervisionComplaintService service, SupervisionTenderSupport tenders, SupervisionTenderNotices notices,
            SupervisionComplaintSupport support, SupervisionKit kit)
        {
            _service = service;
            _tenders = tenders;
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionComplaintDto> Handle(CreateSupervisionComplaintCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (dto, now) = (request.Dto, DateTime.Now);
            var tender = await _tenders.LoadOpenAsync(dto.TenderId, viewer);
            var bid = tender.Bids.FirstOrDefault(b => b.ContractorId == dto.ContractorId)
                ?? throw new InvalidOperationException("لا عرض لهذا المقاول في العملية — يتظلم من قدّم فيها عرضاً");
            if (dto.FiledAt.Date < tender.OpensAt?.Date) throw new InvalidOperationException($"تاريخ التظلم قبل بداية التقديم ({tender.OpensAt:yyyy/MM/dd})");

            var complaint = new SupervisionComplaint
            {
                TenderId = tender.Id,
                Tender = tender,
                ContractorId = bid.ContractorId,
                Contractor = bid.Contractor,
                FiledAt = dto.FiledAt.Date,
                Text = dto.Text.Trim(),
                Decision = SupervisionComplaintDecision.Pending,
                CreatedByUserId = viewer.Id,
                CreatedAt = now
            };
            // يُفتح المالي بعد البت في التظلمات: رمز تزامن العملية يمنع فتحه في لحظة تسجيل تظلم
            tender.UpdatedAt = now;
            await _service.AddAsync(complaint);
            await _support.LogAsync(complaint, SupervisionLogAction.Created, "سجّل", complaint.Text);
            await _notices.StepAsync(tender, [viewer.Id], "تظلم في عملية تعاقد", $"{bid.Contractor.Name}: {SupervisionItemRules.Short(complaint.Text, 150)}", now,
                SupervisionPermissions.DecideComplaint);
            return await _support.DetailAsync(complaint.Id, viewer);
        }
    }
}
