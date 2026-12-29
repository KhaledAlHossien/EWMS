using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Attachments
{
    /// <summary>
    /// صاحب المرفق وما يستطيعه المستخدم فيه بصلاحياته. Project فارغ للمقاول (سجل مشترك بلا فرع) ولقراري لجنتي الفض، وDocument
    /// للوثائق وحدها
    /// </summary>
    public sealed record SupervisionAttachmentOwner(SupervisionEntityType Type, int Id, SupervisionProject? Project, string Label,
        bool CanView, bool CanEdit, SupervisionDocument? Document = null)
    {
        /// <summary>مجلد لكل مشروع (ومعه مرفقات عقوده وكفالاته ووثائقه وعمليات تعاقده)، ولكل مقاول، ولكل فرع (قرارات لجان الفض)</summary>
        public string Folder => Project != null ? $"projects/{Project.Id}" : Document != null ? $"branches/{Document.BranchId}" : $"contractors/{Id}";
    }
}
