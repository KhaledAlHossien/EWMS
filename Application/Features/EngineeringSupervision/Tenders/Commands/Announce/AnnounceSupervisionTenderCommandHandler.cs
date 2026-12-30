using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Announce
{
    /// <summary>الإعلان أو طلب عروض الأسعار: يبدأ الاستلام. موعد مضى مقبول، فقد يُسجَّل بعد وقوعه</summary>
    public class AnnounceSupervisionTenderCommandHandler : IRequestHandler<AnnounceSupervisionTenderCommand, SupervisionTenderDto>
    {
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public AnnounceSupervisionTenderCommandHandler(SupervisionTenderNotices notices, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(AnnounceSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var tender = await _support.LoadOpenAsync(request.Id, viewer);
            SupervisionTenderRules.Ensure(tender, SupervisionTenderStatus.Approved, "يُعلن الطلب");
            var (opensAt, closesAt) = (SupervisionRules.Local(dto.OpensAt), SupervisionRules.Local(dto.ClosesAt));
            var minDays = (await _kit.SettingsAsync(tender.Project.BranchId)).MinAnnouncementDays;
            var reason = SupervisionRules.Clean(dto.ShortPeriodReason);
            if (SupervisionTenderRules.PeriodProblem(tender.Path, opensAt, closesAt, minDays, reason) is string problem) throw new InvalidOperationException(problem);

            tender.AnnouncementNumber = SupervisionRules.Clean(dto.AnnouncementNumber);
            (tender.OpensAt, tender.ClosesAt) = (opensAt, closesAt);
            tender.ReceivingPlace = SupervisionRules.Clean(dto.ReceivingPlace);
            var inquiry = dto.InquiryContact == null ? tender.InquiryContact : SupervisionRules.Clean(dto.InquiryContact);
            var contact = new SupervisionChanges().Add("جهة الاستفسار", tender.InquiryContact, inquiry);
            tender.InquiryContact = inquiry;
            // السبب المكتوب مع مدة كافية لا يُحفظ: وجوده يعني أن المدة قُصّرت بقرار
            tender.ShortPeriodReason = SupervisionTenderRules.PeriodProblem(tender.Path, opensAt, closesAt, minDays, null) == null ? null : reason;
            tender.Status = SupervisionTenderStatus.Receiving;
            var detail = await _support.SaveAsync(tender, dto.RowVersion, viewer, SupervisionLogAction.StatusChanged, "أعلن",
                $"التقديم من {opensAt:yyyy/MM/dd HH:mm} إلى {closesAt:yyyy/MM/dd HH:mm}{(tender.ShortPeriodReason is string why ? $"\nمدة أقصر من المعتاد: {why}" : string.Empty)}{(contact.Any ? $"\n{contact.Text}" : string.Empty)}");
            await _notices.StepAsync(tender, [viewer.Id], "بدأ استلام عروض عملية تعاقد", $"التقديم حتى {closesAt:yyyy/MM/dd HH:mm}", DateTime.Now, SupervisionPermissions.ReceiveBid);
            return detail;
        }
    }
}
