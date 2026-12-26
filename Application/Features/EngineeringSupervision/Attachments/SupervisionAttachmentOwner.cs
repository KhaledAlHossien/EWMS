using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Attachments
{
    /// <summary>صاحب المرفق بصلاحيتي عرضه وتعديله. Project فارغ للمقاول (سجل مشترك بلا فرع)</summary>
    public sealed record SupervisionAttachmentOwner(SupervisionEntityType Type, int Id, SupervisionProject? Project, string Label,
        string ViewPermission, string EditPermission)
    {
        /// <summary>مجلد لكل مشروع (ومعه مرفقات عقوده وكفالاته)، ومجلد لكل مقاول</summary>
        public string Folder => Project == null ? $"contractors/{Id}" : $"projects/{Project.Id}";
    }
}
