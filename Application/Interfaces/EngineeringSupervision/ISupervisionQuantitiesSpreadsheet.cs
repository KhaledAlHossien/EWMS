using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>ملف Excel لكميات محضر الحصر: ينزل ببنود العقد جاهزة، ويعود بالكميات. ويُقبل جدول النموذج الورقي P_04 بعناوينه</summary>
    public interface ISupervisionQuantitiesSpreadsheet
    {
        /// <param name="lines">بنود العقد كلها، وفي المكتوب منها كمياته</param>
        byte[] Template(string title, IReadOnlyCollection<SupervisionQuantityLineDto> lines);
        /// <summary>400 برسالة عربية إن لم يكن الملف ‎.xlsx صالحاً أو نقصت أعمدته أو تجاوز <paramref name="maxRows"/></summary>
        List<SupervisionQuantityRow> Read(Stream file, int maxRows);
    }
}
