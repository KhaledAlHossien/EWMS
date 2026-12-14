namespace Domain.Entities.MapLayers
{
    public class MapEntryFileContent
    {
        public int FileId { get; set; }
        public MapEntryFile File { get; set; } = null!;
        public byte[] Data { get; set; } = [];
    }
}
