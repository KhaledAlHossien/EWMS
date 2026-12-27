using Application.Common;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// أرشفة وثيقة: يدوياً بعد رفع صورتها، أو بآخر توقيع إلكتروني. الأثر والحالة قبل الحفظ (حفظ واحد مع العقد)، والسجل والإشعارات
    /// بعده.
    /// </summary>
    public class SupervisionDocumentArchiver
    {
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionDocumentEffects _effects;
        private readonly SupervisionArchiveNotices _notices;

        public SupervisionDocumentArchiver(SupervisionDocumentSupport support, SupervisionDocumentEffects effects, SupervisionArchiveNotices notices)
        {
            _support = support;
            _effects = effects;
            _notices = notices;
        }

        public async Task ApplyAsync(SupervisionDocument document, DateTime now)
        {
            await _effects.ApplyAsync(document, now);
            document.Status = SupervisionDocumentStatus.Archived;
            document.UpdatedAt = now;
        }

        public async Task AnnounceAsync(SupervisionDocument document, Viewer viewer, DateTime now)
        {
            await _support.LogAsync(document, SupervisionLogAction.Archived, "أرشف",
                document.EffectiveDate is DateTime effective ? $"التاريخ المعتمد: {effective:yyyy/MM/dd}" : null);
            await _notices.NotifyAsync(document, viewer, now);
        }
    }
}
