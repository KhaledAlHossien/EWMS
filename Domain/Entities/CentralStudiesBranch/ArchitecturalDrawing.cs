using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>المخطط المعماري: يصدر أولاً، وله نسخ (Draft-N) يعتمد أولاها CDA ويُبنى عليها الباقي</summary>
    public class ArchitecturalDrawing : ProjectDrawing
    {
        public ArchitecturalDrawing() => Kind = DrawingKind.Architectural;
        public List<ArchitecturalVersion> Versions { get; set; } = [];
    }
}
