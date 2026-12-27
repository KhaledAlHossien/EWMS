using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Update
{
    /// <summary>خطة الزيارة حتى أرشفتها. قبل إدخال النتائج يُشعَر من أُضيف ومن رُفع اسمه، ومن بقي إن تغيّر الموعد</summary>
    public class UpdateSupervisionVisitCommandHandler : IRequestHandler<UpdateSupervisionVisitCommand, SupervisionVisitDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _support;
        private readonly SupervisionVisitNotices _notices;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionVisitCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionVisitSupport support,
            SupervisionVisitNotices notices, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _notices = notices;
            _kit = kit;
        }

        public async Task<SupervisionVisitDto> Handle(UpdateSupervisionVisitCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.FieldVisit);
            var before = await _support.DetailAsync(document.Id, viewer);
            var staff = SupervisionVisitNotices.StaffOf(document);
            await _support.ApplyPlanAsync(request.Dto, document);
            var now = DateTime.Now;
            document.UpdatedAt = now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            var changes = SupervisionVisitChanges.Between(before, after);
            if (changes.Any) await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل", changes.Text);
            if (after.EnteredAt == null)
            {
                var current = SupervisionVisitNotices.StaffOf(document);
                await _notices.AssignedAsync(document, current.Except(staff), viewer, now);
                await _notices.DismissedAsync(document, staff.Except(current), viewer, now, "رُفع اسمك منها");
                if (before.PlannedAt != after.PlannedAt) await _notices.RescheduledAsync(document, current.Intersect(staff), viewer, now);
            }
            return after;
        }
    }
}
