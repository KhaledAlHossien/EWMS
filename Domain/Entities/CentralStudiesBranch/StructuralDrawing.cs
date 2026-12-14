using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    public class StructuralDrawing : ProjectDrawing
    {
        public StructuralDrawing() => Kind = DrawingKind.Structural;
    }
}
