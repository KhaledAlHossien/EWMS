using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>دراسة يُراد فتح مشروع إشراف لها: بياناتها وحالتها، وكود مشروع الإشراف القائم لها إن وُجد</summary>
    public sealed record SupervisionStudyForOpening(SupervisionReadyStudyDto Study, StudyProjectStatus Status, string? OpenedAsCode);
}
