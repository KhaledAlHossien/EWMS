using Application.Features.CentralStudies.Drawings;
using Domain.Entities.CentralStudiesBranch;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>مخططات مشاريع الأفرع الجغرافية: يرفعها التنسيق والارتباط وحده كما وردت، فتُسجَّل معتمدة عند رفعها (2026-12-05)</summary>
public class StudyRegionalDrawingTests
{
    [Theory]
    [InlineData(DrawingKind.Architectural, false, DrawingStatus.InPreparation)]
    [InlineData(DrawingKind.Structural, false, DrawingStatus.InPreparation)]
    [InlineData(DrawingKind.Architectural, true, DrawingStatus.InPreparation)]   // المعماري الجغرافي يُعتمد بنسخه
    [InlineData(DrawingKind.Structural, true, DrawingStatus.Approved)]
    [InlineData(DrawingKind.Mep, true, DrawingStatus.Approved)]
    [InlineData(DrawingKind.Interior, true, DrawingStatus.Approved)]
    [InlineData(DrawingKind.Technical, true, DrawingStatus.Approved)]
    public void A_regional_drawing_other_than_the_architectural_is_approved_when_uploaded(DrawingKind kind, bool regional, DrawingStatus expected) =>
        Assert.Equal(expected, StudyDrawingRules.InitialStatus(kind, regional));

    [Fact]
    public void A_regional_architectural_version_is_approved_when_uploaded_and_a_central_one_waits_for_its_cda()
    {
        Assert.Equal(DrawingStatus.Approved, StudyDrawingRules.InitialVersionStatus(regional: true));
        Assert.Equal(DrawingStatus.InPreparation, StudyDrawingRules.InitialVersionStatus(regional: false));
    }

    [Theory]
    [InlineData(DrawingStatus.Approved, false, true)]        // المركزي المعتمد وقّعه غيره
    [InlineData(DrawingStatus.InPreparation, false, false)]
    [InlineData(DrawingStatus.Rejected, false, false)]
    [InlineData(DrawingStatus.Approved, true, false)]         // الجغرافي يصحّحه رافعه
    [InlineData(DrawingStatus.InPreparation, true, false)]
    public void Only_a_central_approved_drawing_is_locked(DrawingStatus status, bool regional, bool locked) =>
        Assert.Equal(locked, StudyDrawingRules.IsLocked(status, regional));

    [Theory]
    [InlineData(false, 9, true)]    // المركزية: أي قسم مشارك (يُفحص المشاركة في المعالج)
    [InlineData(true, 18, true)]    // قسم التنسيق والارتباط
    [InlineData(true, 9, false)]    // قسم آخر لا يرفع مخططات الفرع الجغرافي
    public void Regional_drawings_are_issued_by_coordination_only(bool regional, int departmentId, bool allowed) =>
        Assert.Equal(allowed, StudyDrawingRules.IssuerAllowed(regional, departmentId, new HashSet<int> { 18 }));

    [Fact]
    public void A_regional_drawing_cannot_be_uploaded_when_the_branch_has_no_coordination_department() =>
        Assert.False(StudyDrawingRules.IssuerAllowed(true, 18, new HashSet<int>()));

    [Theory]
    [InlineData(true, DrawingStatus.Approved)]
    [InlineData(false, DrawingStatus.InPreparation)]
    public void A_regional_architectural_drawing_stays_approved_while_it_has_a_version(bool hasVersions, DrawingStatus expected) =>
        Assert.Equal(expected, StudyDrawingRules.RegionalArchitecturalStatus(hasVersions));
}
