using Domain.Entities.MapLayers;

namespace Application.Interfaces.MapLayers
{
    /// <summary>طبقة مع عدد سجلاتها</summary>
    public sealed record LayerWithCount(MapLayer Layer, int Entries);
}
