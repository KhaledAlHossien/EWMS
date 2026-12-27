using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using ClosedXML.Excel;

namespace Infrastructure.Files
{
    /// <summary>
    /// ملف Excel لكميات محضر الحصر: ينزل ببنود العقد جاهزة ويُملأ في الميدان أو المكتب. ويُقبل جدول النموذج P_04 بعناوينه، وللحصر
    /// الفعلي جدول PC_03_02
    /// </summary>
    public class SupervisionQuantitiesSpreadsheet : ISupervisionQuantitiesSpreadsheet
    {
        private const string SheetName = "الكميات";
        private const int Header = 3;

        private static readonly SupervisionSheetColumn Code = new("كود البند", true, false, 14, "الكود", "رقم البند", "رمز البند");
        private static readonly SupervisionSheetColumn Description =
            new("وصف البند", false, false, 60, "الوصف", "البيان", "البند / وصف العمل", "البند", "وصف العمل");
        private static readonly SupervisionSheetColumn Unit = new("الوحدة", false, false, 10, "الواحدة", "وحدة القياس");
        private static readonly SupervisionSheetColumn Contractor = new("كمية المقاول", false, true, 16, "الكمية المرفوعة (المقاول)", "المقاول");
        private static readonly SupervisionSheetColumn Note = new("ملاحظات", false, false, 30, "الملاحظات", "ملاحظة");
        private static readonly SupervisionSheetColumn ItemId = new("معرّف البند (لا تعدّله)", false, true, 12, "معرّف البند");

        private static readonly SupervisionSheetColumn[] ReportColumns =
        [
            Code, Description, Unit,
            new("كمية فريق التنفيذ", false, true, 16, "الكمية المقاسة (فريق التنفيذ)", "فريق التنفيذ", "التنفيذ"),
            new("كمية فريق الإشراف", false, true, 16, "الكمية المقاسة (فريق الإشراف)", "فريق الإشراف", "الإشراف"),
            Contractor, Note, ItemId
        ];

        private static readonly SupervisionSheetColumn[] SurveyColumns =
        [
            Code, Description, Unit,
            new("كمية فريق المساحة", false, true, 16, "الكمية المقاسة (فريق المساحة)", "فريق المساحة", "المساحة", "الكمية المقاسة"),
            Contractor, Note, ItemId
        ];

        public byte[] Template(string title, IReadOnlyCollection<SupervisionQuantityLineDto> lines, bool survey)
        {
            var columns = survey ? SurveyColumns : ReportColumns;
            using var workbook = new XLWorkbook { RightToLeft = true };
            var sheet = SupervisionSheet.Add(workbook, SheetName, columns, Header);
            SupervisionSheet.Title(sheet, title);
            // عمودان للاطلاع بعد أعمدة القالب: لا يُستوردان
            SupervisionSheet.Information(sheet, Header, columns.Length, "كمية العقد", "المنفَّذ قبل هذا المحضر");

            var row = Header + 1;
            foreach (var line in lines)
            {
                var column = SupervisionSheet.Item(sheet, row, line.Code, line.Description, line.Unit);
                decimal?[] quantities = survey ? [line.SurveyQuantity, line.ContractorQuantity]
                    : [line.ExecutionQuantity, line.SupervisionQuantity, line.ContractorQuantity];
                foreach (var quantity in quantities) SupervisionSheet.Quantity(sheet.Cell(row, column++), quantity);
                SupervisionSheet.Text(sheet.Cell(row, column++), line.Note);
                sheet.Cell(row, column++).Value = line.ContractItemId;
                SupervisionSheet.Quantity(sheet.Cell(row, column++), line.ContractQuantity);
                SupervisionSheet.Quantity(sheet.Cell(row, column), line.PreviousQuantity);
                row++;
            }
            sheet.Range(Header + 1, columns.Length, row - 1, columns.Length + 2).Style.Font.FontColor = XLColor.Gray;
            SupervisionSheet.Landscape(sheet, Header);
            SupervisionSheet.Help(workbook, survey ? SurveyHelp : ReportHelp);
            return SupervisionSheet.Save(workbook);
        }

        private static readonly string[] SharedHelp =
        [
            "• سطر بلا أي كمية يُتجاوز. اكتب 0 لبند قيس ولم يُنفَّذ منه شيء.",
            "• لا تعدّل عمود «معرّف البند»: به يُعرف البند حين يتكرر كوده في العقد.",
            "• الكمية حتى ثلاث منازل عشرية، وما زاد يُقرَّب مع تنبيه.",
            "• كميات الملف تحل محل كميات المحضر كلها. ارفعه أولاً للمعاينة: لا يُحفظ شيء حتى تؤكد، ولا يُحفظ ملف فيه سطر خاطئ."
        ];

        private static readonly string[] ReportHelp =
        [
            "تعليمات محضر حصر الكميات",
            "• املأ كمية فريق التنفيذ أو كمية فريق الإشراف أو كليهما. المعتمد في الحساب كمية فريق الإشراف إن كُتبت، وإلا كمية فريق التنفيذ.",
            "• كمية المقاول للمقارنة، ولا تُحسب وحدها.",
            "• في السطر الأول من الورقة: هل كميات المحضر تراكمية من بداية العقد أم كميات الفترة وحدها. اكتبها على هذا الأساس.",
            .. SharedHelp
        ];

        private static readonly string[] SurveyHelp =
        [
            "تعليمات الحصر الفعلي (فريق المساحة)",
            "• اكتب كمية كل بند كما قاسها فريق المساحة من بداية العقد: هي المعتمدة في الحساب وفي مطابقة الكشوف.",
            "• كمية المقاول للمقارنة، ولا تُحسب وحدها.",
            "• بند لم يُقَس يبقى على آخر كمية له في محاضر الحصر المؤرشفة.",
            .. SharedHelp
        ];

        public List<SupervisionQuantityRow> Read(Stream file, int maxRows, bool survey) =>
            SupervisionSheet.Read(file, SheetName, "قالب المحضر", survey ? SurveyColumns : ReportColumns, maxRows, (row, v) => survey
                ? new SupervisionQuantityRow(row, v[6], v[0], v[1], v[2], string.Empty, string.Empty, v[3], v[4], v[5])
                : new SupervisionQuantityRow(row, v[7], v[0], v[1], v[2], v[3], v[4], string.Empty, v[5], v[6]));
    }
}
