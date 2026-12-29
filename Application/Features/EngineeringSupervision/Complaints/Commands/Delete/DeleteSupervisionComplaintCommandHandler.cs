using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Delete
{
    /// <summary>تظلم سُجّل خطأ ولم يُبتّ فيه</summary>
    public class DeleteSupervisionComplaintCommandHandler : IRequestHandler<DeleteSupervisionComplaintCommand, Unit>
    {
        private readonly ISupervisionComplaintService _service;
        private readonly SupervisionComplaintSupport _support;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionComplaintCommandHandler(ISupervisionComplaintService service, SupervisionComplaintSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionComplaintCommand request, CancellationToken ct)
        {
            var complaint = await _support.LoadPendingAsync(request.Id, await _kit.ViewerAsync());
            await _service.DeleteAsync(complaint);
            await _support.LogAsync(complaint, SupervisionLogAction.Deleted, "حذف");
            return Unit.Value;
        }
    }
}
