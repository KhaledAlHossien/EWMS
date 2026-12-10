using Application.Features.CentralStudies.Drawings;
using Domain.Entities.CentralStudiesBranch;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// المخطط المركزي غير المعماري لا يُرسل للمراجعة دون مرفق للمخطط نفسه، ولا يُحذف آخر ملف له وهو بانتظار المراجعة (2026-12-10).
/// عدّ المرفقات نفسه بالعمود DrawingId وحده، فمرفقات النسخ المعمارية (VersionId) لا تُحسب.
/// </summary>
public class StudyDrawingReviewFilesTests
{
    [Theory]
    [InlineData(DrawingStatus.InPreparation, DrawingStatus.PendingReview, true)]   // إرسال أول
    [InlineData(DrawingStatus.Rejected, DrawingStatus.PendingReview, true)]        // إرسال من جديد بعد الرفض
    [InlineData(DrawingStatus.PendingReview, DrawingStatus.PendingReview, false)]  // تعديل بيانات مخطط مُرسَل أصلاً
    [InlineData(DrawingStatus.Rejected, DrawingStatus.InPreparation, false)]       // إعادته «قيد الإعداد»
    [InlineData(DrawingStatus.InPreparation, DrawingStatus.InPreparation, false)]
    public void Only_sending_a_central_drawing_to_review_needs_its_files(DrawingStatus current, DrawingStatus next, bool needsFiles) =>
        Assert.Equal(needsFiles, StudyDrawingRules.SubmitsForReview(DrawingKind.Structural, false, current, next));

    [Theory]
    [InlineData(DrawingKind.Structural)]
    [InlineData(DrawingKind.Mep)]
    [InlineData(DrawingKind.Interior)]
    [InlineData(DrawingKind.Technical)]
    public void Every_central_kind_but_the_architectural_is_checked(DrawingKind kind) =>
        Assert.True(StudyDrawingRules.SubmitsForReview(kind, false, DrawingStatus.InPreparation, DrawingStatus.PendingReview));

    [Fact]
    public void Architectural_and_regional_drawings_are_not_checked()
    {
        // حالة المعماري تتبع نسخه، والجغرافي معتمد عند رفعه — الخادم يهمل الحالة المرسلة لهما
        Assert.False(StudyDrawingRules.SubmitsForReview(DrawingKind.Architectural, false, DrawingStatus.InPreparation, DrawingStatus.PendingReview));
        Assert.False(StudyDrawingRules.SubmitsForReview(DrawingKind.Structural, true, DrawingStatus.InPreparation, DrawingStatus.PendingReview));
    }

    [Theory]
    [InlineData(DrawingKind.Structural, false, DrawingStatus.PendingReview, true)]
    [InlineData(DrawingKind.Structural, false, DrawingStatus.InPreparation, false)]
    [InlineData(DrawingKind.Structural, false, DrawingStatus.Rejected, false)]
    [InlineData(DrawingKind.Architectural, false, DrawingStatus.PendingReview, false)]
    [InlineData(DrawingKind.Structural, true, DrawingStatus.PendingReview, false)]
    public void The_last_file_is_kept_only_while_a_central_drawing_waits_for_review(DrawingKind kind, bool regional, DrawingStatus status, bool keep) =>
        Assert.Equal(keep, StudyDrawingRules.KeepsLastFile(kind, regional, status));

    [Fact]
    public void The_message_matches_the_one_the_ui_shows() =>
        Assert.Equal("لا يُرسل المخطط للمراجعة دون مرفقات: أرفق ملف المخطط أولاً", StudyDrawingRules.NoFilesForReview);
}
