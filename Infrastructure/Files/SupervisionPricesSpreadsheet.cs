using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using ClosedXML.Excel;

namespace Infrastructure.Files
{
    /// <summary>
    /// ملف Excel لكميات الكشوف في مطابقة الأعمال المنفذة: ينزل ببنود العقد وكمياتها المعتمدة وأسعارها، ويُملأ منه عمود الكشوف.
    /// ويُقبل جدول النموذج PC_04_01 بعناوينه
    /// </summary>
    public class SupervisionPricesSpreadsheet : ISupervisionPricesSpreadsheet
    {
        private const string SheetName = "المطابقة";
        private const int Header = 3;

        private static readonly SupervisionSheetColumn[] Columns =
        [
            new("كود البند", true, false, 14, "الكود", "رقم البند", "رمز البند"),
            new("وصف البند", false, false, 60, "الوصف", "البيان", "البند", "وصف العمل"),
            new("الوحدة", false, false, 10, "الواحدة", "وحدة القياس"),
            new("الكمية الإجمالية في الكشوف", true, true, 18, "كمية الكشوف", "الكمية في الكشوف", "الكشوف"),
            new("ملاحظات", false, false, 30, "الملاحظات", "ملاحظة", "الملاحظات / حسم /إضافة/..."),
            new("معرّف البند (لا تعدّله)", false, true, 12, "معرّف البند")
        ];

        public byte[] Template(string title, IReadOnlyCollection<SupervisionPriceMatchLineDto> lines)
        {
            using var workbook = new XLWorkbook { RightToLeft = true };
            var sheet = SupervisionSheet.Add(workbook, SheetName, Columns, Header);
            SupervisionSheet.MarkRequired(sheet, Columns, Header);
            SupervisionSheet.Title(sheet, title);
            // أربعة أعمدة للاطلاع بعد أعمدة القالب: لا تُستورد
            SupervisionSheet.Information(sheet, Header, Columns.Length, "المعتمدة ميدانياً", "السعر الإفرادي", "الفرق", "قيمة الفرق");

            var row = Header + 1;
            foreach (var line in lines)
            {
                var column = SupervisionSheet.Item(sheet, row, line.Code, line.Description, line.Unit);
                SupervisionSheet.Quantity(sheet.Cell(row, column++), line.StatementsQuantity == 0 ? null : line.StatementsQuantity);
                SupervisionSheet.Text(sheet.Cell(row, column++), line.Note);
                sheet.Cell(row, column++).Value = line.ContractItemId;
                SupervisionSheet.Quantity(sheet.Cell(row, column++), line.ApprovedQuantity);
                SupervisionSheet.Money(sheet.Cell(row, column++), line.UnitPrice);
                SupervisionSheet.Formula(sheet.Cell(row, column++), $"G{row}-D{row}", "#,##0.###");
                SupervisionSheet.Formula(sheet.Cell(row, column), $"ROUND(I{row}*H{row},2)", "#,##0.00");
                row++;
            }
            sheet.Range(Header + 1, Columns.Length, row - 1, Columns.Length + 4).Style.Font.FontColor = XLColor.Gray;
            SupervisionSheet.Landscape(sheet, Header);
            SupervisionSheet.Help(workbook,
                "تعليمات مطابقة الأعمال المنفذة بالكشوف",
                "• املأ عمود «الكمية الإجمالية في الكشوف»: مجموع كمية البند في كل الكشوف المالية. سطر فارغ = لم يرد البند في الكشوف.",
                "• الكمية المعتمدة والسعر من تقرير الكميات المعتمد ومن العقد: للاطلاع، ويكتبهما النظام.",
                "• الفرق السالب يُحسم من المقاول (كشوفه أكثر من المعتمد)، والموجب يُضاف له.",
                "• لا تعدّل عمود «معرّف البند»: به يُعرف البند حين يتكرر كوده في العقد.",
                "• الكمية حتى ثلاث منازل عشرية، وما زاد يُقرَّب مع تنبيه.",
                "• كميات الملف تحل محل كميات الكشوف في المطابقة كلها. ارفعه أولاً للمعاينة: لا يُحفظ شيء حتى تؤكد، ولا يُحفظ ملف فيه سطر خاطئ.");
            return SupervisionSheet.Save(workbook);
        }

        public List<SupervisionPriceRow> Read(Stream file, int maxRows) =>
            SupervisionSheet.Read(file, SheetName, "قالب المطابقة", Columns, maxRows, (row, v) => new SupervisionPriceRow(row, v[5], v[0], v[1], v[2], v[3], v[4]));
    }
}
