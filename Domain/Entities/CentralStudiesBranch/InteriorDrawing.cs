using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    public class InteriorDrawing : ProjectDrawing
    {
        public InteriorDrawing() => Kind = DrawingKind.Interior;
    }
}
