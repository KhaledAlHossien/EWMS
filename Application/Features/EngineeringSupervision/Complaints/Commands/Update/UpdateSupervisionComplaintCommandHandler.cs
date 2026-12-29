using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Update
{
    /// <summary>تاريخه ونصّه قبل البت فيه؛ العملية والمتظلم لا يتغيران</summary>
    public class UpdateSupervisionComplaintCommandHandler : IRequestHandler<UpdateSupervisionComplaintCommand, SupervisionComplaintDto>
    {
        private readonly ISupervisionComplaintService _service;
        private readonly SupervisionComplaintSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionComplaintCommandHandler(ISupervisionComplaintService service, SupervisionComplaintSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionComplaintDto> Handle(UpdateSupervisionComplaintCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var complaint = await _support.LoadPendingAsync(request.Id, viewer);
            var (filedAt, text) = (request.Dto.FiledAt.Date, request.Dto.Text.Trim());
            if (filedAt < complaint.Tender.OpensAt?.Date) throw new InvalidOperationException($"تاريخ التظلم قبل بداية التقديم ({complaint.Tender.OpensAt:yyyy/MM/dd})");
            var changes = new SupervisionChanges().Add("تاريخه", complaint.FiledAt, filedAt).AddLong("نصّه", complaint.Text, text);
            (complaint.FiledAt, complaint.Text) = (filedAt, text);
            await _service.UpdateAsync(complaint, request.Dto.RowVersion);
            if (changes.Any) await _support.LogAsync(complaint, SupervisionLogAction.Edited, "عدّل", changes.Text);
            return await _support.DetailAsync(complaint.Id, viewer);
        }
    }
}
