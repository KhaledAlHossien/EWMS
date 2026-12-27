using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>ملف Excel لمواد تقرير مطابقة المستودع (P_05)</summary>
    public interface ISupervisionMaterialsSpreadsheet
    {
        /// <param name="lines">مواد التقرير المكتوبة؛ فارغة = سطر مثال</param>
        byte[] Template(string title, IReadOnlyCollection<SupervisionMaterialLineDto> lines);
        /// <summary>400 برسالة عربية إن لم يكن الملف ‎.xlsx صالحاً أو نقصت أعمدته أو تجاوز <paramref name="maxRows"/></summary>
        List<SupervisionMaterialRow> Read(Stream file, int maxRows);
    }
}
