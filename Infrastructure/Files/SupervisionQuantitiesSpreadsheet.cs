using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using ClosedXML.Excel;

namespace Infrastructure.Files
{
    /// <summary>ملف Excel لكميات محضر الحصر: ينزل ببنود العقد جاهزة ويُملأ في الميدان أو المكتب. ويُقبل جدول النموذج P_04 بعناوينه</summary>
    public class SupervisionQuantitiesSpreadsheet : ISupervisionQuantitiesSpreadsheet
    {
        private const string SheetName = "الكميات";
        private const int Header = 3;

        private static readonly SupervisionSheetColumn[] Columns =
        [
            new("كود البند", true, false, 14, "الكود", "رقم البند", "رمز البند"),
            new("وصف البند", false, false, 60, "الوصف", "البيان", "البند / وصف العمل", "البند", "وصف العمل"),
            new("الوحدة", false, false, 10, "الواحدة", "وحدة القياس"),
            new("كمية فريق التنفيذ", false, true, 16, "الكمية المقاسة (فريق التنفيذ)", "فريق التنفيذ", "التنفيذ"),
            new("كمية فريق الإشراف", false, true, 16, "الكمية المقاسة (فريق الإشراف)", "فريق الإشراف", "الإشراف"),
            new("كمية المقاول", false, true, 16, "الكمية المرفوعة (المقاول)", "المقاول"),
            new("ملاحظات", false, false, 30, "الملاحظات", "ملاحظة"),
            new("معرّف البند (لا تعدّله)", false, true, 12, "معرّف البند"),
        ];

        public byte[] Template(string title, IReadOnlyCollection<SupervisionQuantityLineDto> lines)
        {
            using var workbook = new XLWorkbook { RightToLeft = true };
            var sheet = SupervisionSheet.Add(workbook, SheetName, Columns, Header);
            SupervisionSheet.Title(sheet, title);
            // عمودان للاطلاع بعد أعمدة القالب: لا يُستوردان
            string[] information = ["كمية العقد", "المنفَّذ قبل هذا المحضر"];
            for (var i = 0; i < information.Length; i++)
            {
                sheet.Cell(Header, Columns.Length + 1 + i).Value = information[i];
                sheet.Column(Columns.Length + 1 + i).Width = 16;
            }
            SupervisionSheet.StyleHeader(sheet.Range(Header, Columns.Length + 1, Header, Columns.Length + information.Length));

            var row = Header + 1;
            foreach (var line in lines)
            {
                SupervisionSheet.Text(sheet.Cell(row, 1), line.Code);
                SupervisionSheet.Text(sheet.Cell(row, 2), line.Description);
                sheet.Cell(row, 2).Style.Alignment.WrapText = true;
                SupervisionSheet.Text(sheet.Cell(row, 3), line.Unit);
                SupervisionSheet.Quantity(sheet.Cell(row, 4), line.ExecutionQuantity);
                SupervisionSheet.Quantity(sheet.Cell(row, 5), line.SupervisionQuantity);
                SupervisionSheet.Quantity(sheet.Cell(row, 6), line.ContractorQuantity);
                SupervisionSheet.Text(sheet.Cell(row, 7), line.Note);
                sheet.Cell(row, 8).Value = line.ContractItemId;
                SupervisionSheet.Quantity(sheet.Cell(row, 9), line.ContractQuantity);
                SupervisionSheet.Quantity(sheet.Cell(row, 10), line.PreviousQuantity);
                row++;
            }
            sheet.Range(Header + 1, 8, row - 1, 10).Style.Font.FontColor = XLColor.Gray;
            SupervisionSheet.Landscape(sheet, Header);
            SupervisionSheet.Help(workbook,
                "تعليمات محضر حصر الكميات",
                "• املأ كمية فريق التنفيذ أو كمية فريق الإشراف أو كليهما. المعتمد في الحساب كمية فريق الإشراف إن كُتبت، وإلا كمية فريق التنفيذ.",
                "• كمية المقاول للمقارنة، ولا تُحسب وحدها.",
                "• في السطر الأول من الورقة: هل كميات المحضر تراكمية من بداية العقد أم كميات الفترة وحدها. اكتبها على هذا الأساس.",
                "• سطر بلا أي كمية يُتجاوز. اكتب 0 لبند قيس ولم يُنفَّذ منه شيء.",
                "• لا تعدّل عمود «معرّف البند»: به يُعرف البند حين يتكرر كوده في العقد.",
                "• الكمية حتى ثلاث منازل عشرية، وما زاد يُقرَّب مع تنبيه.",
                "• كميات الملف تحل محل كميات المحضر كلها. ارفعه أولاً للمعاينة: لا يُحفظ شيء حتى تؤكد، ولا يُحفظ ملف فيه سطر خاطئ.");
            return SupervisionSheet.Save(workbook);
        }

        public List<SupervisionQuantityRow> Read(Stream file, int maxRows) =>
            SupervisionSheet.Read(file, SheetName, "قالب المحضر", Columns, maxRows,
                (row, v) => new SupervisionQuantityRow(row, v[7], v[0], v[1], v[2], v[3], v[4], v[5], v[6]));
    }
}
