using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>ملف Excel لكميات الكشوف في مطابقة PC_04_01: ينزل ببنود العقد وكمياتها المعتمدة وأسعارها، ويعود بكميات الكشوف</summary>
    public interface ISupervisionPricesSpreadsheet
    {
        /// <param name="lines">بنود العقد كلها، وفي المكتوب منها كميته في الكشوف</param>
        byte[] Template(string title, IReadOnlyCollection<SupervisionPriceMatchLineDto> lines);
        /// <summary>400 برسالة عربية إن لم يكن الملف ‎.xlsx صالحاً أو نقصت أعمدته أو تجاوز <paramref name="maxRows"/></summary>
        List<SupervisionPriceRow> Read(Stream file, int maxRows);
    }
}
