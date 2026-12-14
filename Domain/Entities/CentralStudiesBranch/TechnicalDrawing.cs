using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>المخطط التقني (قسم مستقبلي)</summary>
    public class TechnicalDrawing : ProjectDrawing
    {
        public TechnicalDrawing() => Kind = DrawingKind.Technical;
    }
}
