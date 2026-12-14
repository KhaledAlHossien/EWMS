namespace Application.DTOs.Response.MapLayers
{
    /// <summary>
    /// خريطة فرع (2026-10-11): طبقات تُبنى من بيانات الفرع نفسه، بلا أي إعداد يربط فرعاً بخريطة.
    /// الطبقة الأولى «تركيبات الأجهزة» = المواقع التي فيها تركيبات مسجّلة باسم الفرع. الإصدار 1.2.0 يضيف
    /// طبقات يعرّفها كل فرع بحقوله (Kind = "entries") دون تغيير هذا الشكل.
    /// </summary>
    public class BranchMapDto
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;

        /// <summary>فارغة = لا توجد بيانات خريطة لهذا الفرع بعد</summary>
        public List<MapLayerDto> Layers { get; set; } = [];
    }
}
