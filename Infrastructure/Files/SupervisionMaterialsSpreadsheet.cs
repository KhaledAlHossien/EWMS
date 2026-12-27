using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using ClosedXML.Excel;

namespace Infrastructure.Files
{
    /// <summary>ملف Excel لمواد تقرير المطابقة: ينزل بمواد التقرير (أو بسطر مثال)، ويُقبل جدول النموذج P_05 بعناوينه</summary>
    public class SupervisionMaterialsSpreadsheet : ISupervisionMaterialsSpreadsheet
    {
        private const string SheetName = "المواد";
        private const int Header = 3;

        private static readonly SupervisionSheetColumn[] Columns =
        [
            new("كود المادة", false, false, 14, "الكود", "رمز المادة", "رقم المادة"),
            new("المادة", true, false, 50, "اسم المادة", "بيان المادة", "البيان"),
            new("الوحدة", true, false, 10, "الواحدة", "وحدة القياس"),
            new("الكمية المسحوبة", true, true, 16, "الكمية المسحوبة من المستودع", "المسحوبة"),
            new("الكمية المنفذة", false, true, 16, "المنفذة"),
            new("الكمية المعادة", false, true, 16, "المعادة", "المرتجعة", "الكمية المرتجعة"),
            new("السعر الإفرادي", false, true, 16, "سعر الوحدة", "سعر الواحدة"),
            new("الإجراء المقترح", false, false, 40, "الإجراء"),
        ];

        public byte[] Template(string title, IReadOnlyCollection<SupervisionMaterialLineDto> lines)
        {
            using var workbook = new XLWorkbook { RightToLeft = true };
            var sheet = SupervisionSheet.Add(workbook, SheetName, Columns, Header);
            SupervisionSheet.Title(sheet, title);
            SupervisionSheet.MarkRequired(sheet, Columns, Header);
            // محسوبان كما في النموذج الورقي، ولا يُستوردان
            string[] computed = ["الفرق في الكمية", "السعر الإجمالي"];
            for (var i = 0; i < computed.Length; i++)
            {
                sheet.Cell(Header, Columns.Length + 1 + i).Value = computed[i];
                sheet.Column(Columns.Length + 1 + i).Width = 16;
            }
            SupervisionSheet.StyleHeader(sheet.Range(Header, Columns.Length + 1, Header, Columns.Length + computed.Length));

            var row = Header + 1;
            if (lines.Count == 0)
            {
                WriteRow(sheet, row, new SupervisionMaterialLineDto
                {
                    MaterialCode = "1.10",
                    Material = $"{SupervisionSheet.ExampleMark}: حديد مبروم قطر 12",
                    Unit = "طن",
                    WithdrawnQuantity = 20,
                    ExecutedQuantity = 18.5m,
                    ReturnedQuantity = 1,
                    UnitPrice = 650,
                    ProposedAction = "إعادة الباقي إلى المستودع"
                });
                sheet.Range(row, 1, row, Columns.Length + computed.Length).Style.Font.FontColor = XLColor.Gray;
            }
            foreach (var line in lines) WriteRow(sheet, row++, line);
            SupervisionSheet.Landscape(sheet, Header);
            SupervisionSheet.Help(workbook,
                "تعليمات مطابقة مواد المستودع",
                "• الأعمدة الحمراء مطلوبة: المادة، الوحدة، الكمية المسحوبة. والمنفذة والمعادة إن تُركتا فارغتين فهما 0.",
                "• الفرق = المسحوبة − المنفذة − المعادة، والسعر الإجمالي = الفرق × السعر الإفرادي: يُحسبان وحدهما ولا يُستوردان.",
                "• اكتب الإجراء المقترح لكل مادة فيها فرق.",
                "• مواد الملف تحل محل مواد التقرير كلها. ارفعه أولاً للمعاينة: لا يُحفظ شيء حتى تؤكد، ولا يُحفظ ملف فيه سطر خاطئ.");
            return SupervisionSheet.Save(workbook);
        }

        private static void WriteRow(IXLWorksheet sheet, int row, SupervisionMaterialLineDto line)
        {
            SupervisionSheet.Text(sheet.Cell(row, 1), line.MaterialCode);
            SupervisionSheet.Text(sheet.Cell(row, 2), line.Material);
            sheet.Cell(row, 2).Style.Alignment.WrapText = true;
            SupervisionSheet.Text(sheet.Cell(row, 3), line.Unit);
            SupervisionSheet.Quantity(sheet.Cell(row, 4), line.WithdrawnQuantity);
            SupervisionSheet.Quantity(sheet.Cell(row, 5), line.ExecutedQuantity);
            SupervisionSheet.Quantity(sheet.Cell(row, 6), line.ReturnedQuantity);
            SupervisionSheet.Money(sheet.Cell(row, 7), line.UnitPrice);
            SupervisionSheet.Text(sheet.Cell(row, 8), line.ProposedAction);
            SupervisionSheet.Formula(sheet.Cell(row, 9), $"D{row}-E{row}-F{row}", "#,##0.###");
            SupervisionSheet.Formula(sheet.Cell(row, 10), $"ROUND(I{row}*G{row},2)", "#,##0.00");
        }

        public List<SupervisionMaterialRow> Read(Stream file, int maxRows) =>
            SupervisionSheet.Read(file, SheetName, "قالب التقرير", Columns, maxRows,
                (row, v) => new SupervisionMaterialRow(row, v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7]));
    }
}
