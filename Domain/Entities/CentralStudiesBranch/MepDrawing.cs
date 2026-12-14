using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>كهرباء وميكانيك: قسم واحد يصدر مخططاً واحداً</summary>
    public class MepDrawing : ProjectDrawing
    {
        public MepDrawing() => Kind = DrawingKind.Mep;
    }
}
