using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using ClosedXML.Excel;

namespace Infrastructure.Files
{
    /// <summary>ملف Excel لبنود الإشراف: قالب، وتصدير جدول الكميات، وقراءة الاستيراد. أسماء الأعمدة تُضبط حين يصل جدول حقيقي من الفرع</summary>
    public class SupervisionItemsSpreadsheet : ISupervisionItemsSpreadsheet
    {
        private const string SheetName = "البنود";

        private static readonly SupervisionSheetColumn[] Columns =
        [
            new("كود البند", true, false, 14, "الكود", "رقم البند", "رمز البند"),
            new("الباب", false, false, 20, "الاختصاص", "القسم", "الفصل"),
            new("وصف البند", true, false, 70, "الوصف", "البيان", "وصف الأعمال", "بيان الأعمال", "اسم البند", "البند / وصف العمل"),
            new("الوحدة", true, false, 12, "الواحدة", "وحدة القياس", "واحدة القياس"),
            new("الكمية", true, true, 14, "الكميات"),
            new("السعر الإفرادي", false, true, 16, "سعر الوحدة", "سعر الواحدة", "السعر"),
        ];

        public byte[] Template()
        {
            using var workbook = new XLWorkbook { RightToLeft = true };
            var sheet = SupervisionSheet.Add(workbook, SheetName, Columns, 1);
            SupervisionSheet.MarkRequired(sheet, Columns, 1);
            for (var c = 1; c <= 4; c++) sheet.Column(c).Style.NumberFormat.Format = "@";   // «1.10» يبقى كما كُتب ولا يصير 1.1
            WriteRow(sheet, 2, new SupervisionBoqItemDto
            {
                Code = "1.10",
                Section = "الأعمال المدنية",
                Description = $"{SupervisionSheet.ExampleMark}: حفريات الأساسات في تربة عادية",
                Unit = "م3",
                Quantity = 125.5m,
                EstimatedUnitPrice = 4.25m
            }, withPrices: true);
            sheet.Range(2, 1, 2, Columns.Length).Style.Font.FontColor = XLColor.Gray;
            SupervisionSheet.Help(workbook,
                "تعليمات استيراد البنود",
                "• القالب نفسه لجدول الكميات ولبنود العقد.",
                "• الأعمدة الحمراء مطلوبة: كود البند، وصف البند، الوحدة، الكمية. الباب والسعر الإفرادي اختياريان في جدول الكميات، والسعر مطلوب في بنود العقد.",
                "• كل سطر بند واحد. احذف أسطر العناوين الفرعية والمجاميع.",
                "• الكمية حتى ثلاث منازل عشرية والسعر حتى منزلتين، وما زاد يُقرَّب مع تنبيه.",
                "• في العقد: بند كوده موجود في جدول الكميات المعمول به يُربط به ويُؤخذ وصفه ووحدته من الجدول.",
                "• لتعبئة أسعار مقاول: نزّل جدول الكميات من النظام بخيار «للتسعير»، واملأ عمود السعر، ثم استورده في العقد.",
                "• ارفع الملف أولاً للمعاينة. لا يُحفظ شيء حتى تؤكد، ولا يُحفظ ملف فيه سطر خاطئ.",
                $"• الحد الأقصى {SupervisionItemRules.MaxItems} بند في الملف.");
            return SupervisionSheet.Save(workbook);
        }

        public byte[] Export(string title, IReadOnlyCollection<SupervisionBoqItemDto> items, bool withPrices)
        {
            using var workbook = new XLWorkbook { RightToLeft = true };
            const int header = 3;
            var sheet = SupervisionSheet.Add(workbook, SheetName, Columns, header);
            SupervisionSheet.Title(sheet, title);
            // الإجمالي معادلة: يُحسب وحده حين يملأ المقاول الأسعار (والاستيراد يتجاهل عموده)
            var totalColumn = Columns.Length + 1;
            sheet.Cell(header, totalColumn).Value = "الإجمالي";
            sheet.Column(totalColumn).Width = 18;
            SupervisionSheet.StyleHeader(sheet.Cell(header, totalColumn).AsRange());

            var row = header + 1;
            foreach (var item in items)
            {
                WriteRow(sheet, row, item, withPrices);
                SupervisionSheet.Formula(sheet.Cell(row, totalColumn), $"ROUND(E{row}*F{row},2)", "#,##0.00");
                row++;
            }
            if (items.Count > 0)
            {
                sheet.Cell(1, totalColumn - 1).Value = "المجموع";
                SupervisionSheet.Formula(sheet.Cell(1, totalColumn), $"SUM(G{header + 1}:G{row - 1})", "#,##0.00");
                sheet.Range(1, totalColumn - 1, 1, totalColumn).Style.Font.Bold = true;
            }
            SupervisionSheet.Landscape(sheet, header);
            return SupervisionSheet.Save(workbook);
        }

        private static void WriteRow(IXLWorksheet sheet, int row, SupervisionBoqItemDto item, bool withPrices)
        {
            SupervisionSheet.Text(sheet.Cell(row, 1), item.Code);
            SupervisionSheet.Text(sheet.Cell(row, 2), item.Section);
            SupervisionSheet.Text(sheet.Cell(row, 3), item.Description);
            sheet.Cell(row, 3).Style.Alignment.WrapText = true;
            SupervisionSheet.Text(sheet.Cell(row, 4), item.Unit);
            SupervisionSheet.Quantity(sheet.Cell(row, 5), item.Quantity);
            SupervisionSheet.Money(sheet.Cell(row, 6), withPrices ? item.EstimatedUnitPrice : null);
        }

        public List<SupervisionItemRow> Read(Stream file, int maxRows) =>
            SupervisionSheet.Read(file, SheetName, "قالب البنود", Columns, maxRows, (row, v) => new SupervisionItemRow(row, v[0], v[1], v[2], v[3], v[4], v[5]));
    }
}
