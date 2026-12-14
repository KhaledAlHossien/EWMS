using Domain.Entities.MapLayers;

namespace Application.Interfaces.MapLayers
{
    /// <summary>ملفات تُربط بالسجل أو تُحذف منه مع حفظه (نفس المعاملة)</summary>
    public sealed record MapEntryFileChanges(IReadOnlyList<MapEntryFile> Attach, IReadOnlyList<MapEntryFile> Remove)
    {
        public static readonly MapEntryFileChanges None = new([], []);
    }
}
