using Domain.Entities.DeviceInventory;

namespace Application.Interfaces.DeviceInventory
{
    /// <summary>موقع مع عدد تركيباته (كلها، والتي تعمل) — ضمن حدّ تركيبات المستخدم</summary>
    public sealed record SiteWithCounts(Site Site, int Installations, int Active);
}
