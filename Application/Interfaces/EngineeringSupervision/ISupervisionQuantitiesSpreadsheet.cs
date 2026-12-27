using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// ملف Excel لكميات محضر الحصر: ينزل ببنود العقد جاهزة، ويعود بالكميات. ويُقبل جدولا النموذجين الورقيين P_04 وPC_03_02 بعناوينهما
    /// </summary>
    public interface ISupervisionQuantitiesSpreadsheet
    {
        /// <param name="lines">بنود العقد كلها، وفي المكتوب منها كمياته</param>
        /// <param name="survey">الحصر الفعلي: عمود فريق المساحة بدل فريقي التنفيذ والإشراف</param>
        byte[] Template(string title, IReadOnlyCollection<SupervisionQuantityLineDto> lines, bool survey);
        /// <summary>400 برسالة عربية إن لم يكن الملف ‎.xlsx صالحاً أو نقصت أعمدته أو تجاوز <paramref name="maxRows"/></summary>
        List<SupervisionQuantityRow> Read(Stream file, int maxRows, bool survey);
    }
}
