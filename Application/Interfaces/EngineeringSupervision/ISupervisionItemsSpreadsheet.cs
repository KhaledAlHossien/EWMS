using Application.DTOs.Response.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// ملف Excel للبنود: صيغة واحدة لجدول الكميات ولبنود العقد (كود، باب، وصف، وحدة، كمية، سعر إفرادي). جدول الكميات المصدَّر
    /// يُستورد كما هو: يُنزَّل، تُكتب أسعار المقاول، ثم يُستورد إلى العقد.
    /// </summary>
    public interface ISupervisionItemsSpreadsheet
    {
        /// <summary>قالب فارغ فيه سطر مثال وصفحة تعليمات</summary>
        byte[] Template();
        /// <param name="withPrices">false = عمود السعر فارغ (لا صلاحية لرؤية الأسعار التقديرية، أو ليُملأ بأسعار المقاول)</param>
        byte[] Export(string title, IReadOnlyCollection<SupervisionBoqItemDto> items, bool withPrices);
        /// <summary>400 برسالة عربية إن لم يكن الملف ‎.xlsx صالحاً أو نقصت أعمدته أو تجاوز <paramref name="maxRows"/></summary>
        List<SupervisionItemRow> Read(Stream file, int maxRows);
    }
}
