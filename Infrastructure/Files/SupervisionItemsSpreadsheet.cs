using System.Globalization;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.Maintenance;
using Application.Interfaces.EngineeringSupervision;
using ClosedXML.Excel;

namespace Infrastructure.Files
{
    /// <summary>
    /// ملف Excel لبنود الإشراف (ClosedXML): قالب، وتصدير جدول الكميات، وقراءة الاستيراد. سطر العناوين يُعرف بأسمائه لا بموضعه
    /// (قد تسبقه أسطر عنوان)، والعمود يُقبل بأكثر من اسم حتى يصل جدول حقيقي من الفرع وتُضبط الأسماء عليه.
    /// </summary>
    public class SupervisionItemsSpreadsheet : ISupervisionItemsSpreadsheet
    {
        private const string SheetName = "البنود";
        private const string ExampleMark = "مثال — احذف هذا السطر";
        /// <summary>سطر العناوين يُبحث عنه في أول هذا العدد من الأسطر</summary>
        private const int HeaderSearchRows = 20;
        private const int CodeColumn = 0, SectionColumn = 1, DescriptionColumn = 2, UnitColumn = 3, QuantityColumn = 4, PriceColumn = 5;

        // عنوان العمود في القالب والتصدير، وأسماؤه المقبولة في الاستيراد
        private static readonly (string Header, bool Required, string[] Names)[] Columns =
        [
            ("كود البند", true, ["كود البند", "الكود", "رقم البند", "رمز البند"]),
            ("الباب", false, ["الباب", "الاختصاص", "القسم", "الفصل"]),
            ("وصف البند", true, ["وصف البند", "الوصف", "البيان", "وصف الأعمال", "بيان الأعمال", "اسم البند"]),
            ("الوحدة", true, ["الوحدة", "الواحدة", "وحدة القياس", "واحدة القياس"]),
            ("الكمية", true, ["الكمية", "الكميات"]),
            ("السعر الإفرادي", false, ["السعر الإفرادي", "سعر الوحدة", "سعر الواحدة", "السعر"]),
        ];

        private static readonly Dictionary<string, int> ColumnByName = Columns
            .SelectMany((c, index) => c.Names.Select(name => (Key: MaintenanceClients.NormalizeName(name), index)))
            .ToDictionary(x => x.Key, x => x.index);

        // ════════════════════ الكتابة ════════════════════

        public byte[] Template()
        {
            using var workbook = new XLWorkbook { RightToLeft = true };
            var sheet = NewSheet(workbook, 1);
            foreach (var column in new[] { CodeColumn, SectionColumn, DescriptionColumn, UnitColumn })
                sheet.Column(column + 1).Style.NumberFormat.Format = "@";   // «1.10» يبقى كما كُتب ولا يصير 1.1
            for (var c = 0; c < Columns.Length; c++)
                if (Columns[c].Required) sheet.Cell(1, c + 1).Style.Font.FontColor = XLColor.FromHtml("#B42318");

            WriteRow(sheet, 2, new SupervisionBoqItemDto
            {
                Code = "1.10",
                Section = "الأعمال المدنية",
                Description = $"{ExampleMark}: حفريات الأساسات في تربة عادية",
                Unit = "م3",
                Quantity = 125.5m,
                EstimatedUnitPrice = 4.25m
            }, withPrices: true);
            sheet.Range(2, 1, 2, Columns.Length).Style.Font.FontColor = XLColor.Gray;
            SetWidths(sheet);

            var help = workbook.Worksheets.Add("تعليمات");
            help.RightToLeft = true;
            string[] lines =
            [
                "تعليمات استيراد البنود",
                "• القالب نفسه لجدول الكميات ولبنود العقد.",
                "• الأعمدة الحمراء مطلوبة: كود البند، وصف البند، الوحدة، الكمية. الباب والسعر الإفرادي اختياريان في جدول الكميات، والسعر مطلوب في بنود العقد.",
                "• كل سطر بند واحد. احذف أسطر العناوين الفرعية والمجاميع.",
                "• الكمية حتى ثلاث منازل عشرية والسعر حتى منزلتين، وما زاد يُقرَّب مع تنبيه.",
                "• في العقد: بند كوده موجود في جدول الكميات المعمول به يُربط به ويُؤخذ وصفه ووحدته من الجدول.",
                "• لتعبئة أسعار مقاول: نزّل جدول الكميات من النظام بخيار «للتسعير»، واملأ عمود السعر، ثم استورده في العقد.",
                "• ارفع الملف أولاً للمعاينة. لا يُحفظ شيء حتى تؤكد، ولا يُحفظ ملف فيه سطر خاطئ.",
                $"• الحد الأقصى {SupervisionItemRules.MaxItems} بند في الملف.",
            ];
            for (var i = 0; i < lines.Length; i++) help.Cell(i + 1, 1).Value = lines[i];
            help.Cell(1, 1).Style.Font.Bold = true;
            help.Column(1).Width = 120;
            return Save(workbook);
        }

        public byte[] Export(string title, IReadOnlyCollection<SupervisionBoqItemDto> items, bool withPrices)
        {
            using var workbook = new XLWorkbook { RightToLeft = true };
            const int header = 3;
            var sheet = NewSheet(workbook, header);
            sheet.Cell(1, 1).Value = title;
            sheet.Cell(1, 1).Style.Font.Bold = true;
            sheet.Cell(1, 1).Style.Font.FontSize = 13;
            // الإجمالي معادلة: يُحسب وحده حين يملأ المقاول الأسعار (والاستيراد يتجاهل عموده)
            var totalColumn = Columns.Length + 1;
            sheet.Cell(header, totalColumn).Value = "الإجمالي";
            StyleHeader(sheet.Cell(header, totalColumn).AsRange());

            var row = header + 1;
            foreach (var item in items)
            {
                WriteRow(sheet, row, item, withPrices);
                sheet.Cell(row, totalColumn).FormulaA1 = $"ROUND(E{row}*F{row},2)";
                sheet.Cell(row, totalColumn).Style.NumberFormat.Format = "#,##0.00";
                row++;
            }
            if (items.Count > 0)
            {
                sheet.Cell(1, totalColumn - 1).Value = "المجموع";
                sheet.Cell(1, totalColumn).FormulaA1 = $"SUM(G{header + 1}:G{row - 1})";
                sheet.Cell(1, totalColumn).Style.NumberFormat.Format = "#,##0.00";
                sheet.Range(1, totalColumn - 1, 1, totalColumn).Style.Font.Bold = true;
            }
            SetWidths(sheet);
            sheet.Column(totalColumn).Width = 18;
            sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
            sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            sheet.PageSetup.FitToPages(1, 0);
            sheet.PageSetup.SetRowsToRepeatAtTop(header, header);
            return Save(workbook);
        }

        private static IXLWorksheet NewSheet(XLWorkbook workbook, int headerRow)
        {
            var sheet = workbook.Worksheets.Add(SheetName);
            sheet.RightToLeft = true;
            for (var c = 0; c < Columns.Length; c++) sheet.Cell(headerRow, c + 1).Value = Columns[c].Header;
            StyleHeader(sheet.Range(headerRow, 1, headerRow, Columns.Length));
            sheet.SheetView.FreezeRows(headerRow);
            return sheet;
        }

        private static void StyleHeader(IXLRange header)
        {
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8F0EA");
            header.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        }

        private static void WriteRow(IXLWorksheet sheet, int row, SupervisionBoqItemDto item, bool withPrices)
        {
            string?[] texts = [item.Code, item.Section, item.Description, item.Unit];
            for (var c = 0; c < texts.Length; c++)
            {
                var cell = sheet.Cell(row, c + 1);
                cell.Style.NumberFormat.Format = "@";
                if (!string.IsNullOrEmpty(texts[c])) cell.SetValue(texts[c]);
            }
            sheet.Cell(row, DescriptionColumn + 1).Style.Alignment.WrapText = true;
            sheet.Cell(row, QuantityColumn + 1).Value = item.Quantity;
            sheet.Cell(row, QuantityColumn + 1).Style.NumberFormat.Format = "#,##0.###";
            if (withPrices && item.EstimatedUnitPrice is decimal price) sheet.Cell(row, PriceColumn + 1).Value = price;
            sheet.Cell(row, PriceColumn + 1).Style.NumberFormat.Format = "#,##0.00";
        }

        private static void SetWidths(IXLWorksheet sheet)
        {
            double[] widths = [14, 20, 70, 12, 14, 16];
            for (var c = 0; c < widths.Length; c++) sheet.Column(c + 1).Width = widths[c];
        }

        private static byte[] Save(XLWorkbook workbook)
        {
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        // ════════════════════ القراءة ════════════════════

        public List<SupervisionItemRow> Read(Stream file, int maxRows)
        {
            XLWorkbook workbook;
            try { workbook = new XLWorkbook(file); }
            catch (Exception) { throw new InvalidOperationException("تعذّرت قراءة الملف — ارفع ملف Excel بصيغة ‎.xlsx (استخدم قالب البنود)"); }

            using (workbook)
            {
                var sheet = workbook.Worksheets.FirstOrDefault(w => w.Name == SheetName) ?? workbook.Worksheet(1);
                if (sheet.FirstRowUsed() == null) throw new InvalidOperationException("الملف فارغ");
                var (headerRow, positions) = FindHeader(sheet);

                var rows = new List<SupervisionItemRow>();
                foreach (var row in sheet.RowsUsed().Where(r => r.RowNumber() > headerRow))
                {
                    string Text(int column) => positions.TryGetValue(column, out var position) ? CellText(row.Cell(position), column >= QuantityColumn) : string.Empty;
                    var item = new SupervisionItemRow(row.RowNumber(), Text(CodeColumn), Text(SectionColumn), Text(DescriptionColumn), Text(UnitColumn),
                        Text(QuantityColumn), Text(PriceColumn));
                    // سطر المثال في القالب، وسطر بلا أي قيمة في أعمدتنا (تنسيق أو معادلة إجمالي فقط)
                    if (item.Description.StartsWith(ExampleMark, StringComparison.Ordinal)
                        || (item.Code + item.Section + item.Description + item.Unit + item.Quantity + item.UnitPrice).Length == 0) continue;
                    rows.Add(item);
                    if (rows.Count > maxRows) throw new InvalidOperationException($"في الملف أكثر من {maxRows} بند — قسّمه أو احذف ما لا يلزم");
                }
                return rows.Count > 0 ? rows : throw new InvalidOperationException("لا بنود في الملف — اكتبها تحت سطر العناوين");
            }
        }

        /// <summary>أول سطر فيه الأعمدة المطلوبة كلها؛ وإلا رسالة بما ينقص أقرب سطر إلى العناوين</summary>
        private static (int Row, Dictionary<int, int> Positions) FindHeader(IXLWorksheet sheet)
        {
            Dictionary<int, int> best = [];
            foreach (var row in sheet.RowsUsed().Take(HeaderSearchRows))
            {
                var positions = new Dictionary<int, int>();
                foreach (var cell in row.CellsUsed())
                    if (ColumnByName.TryGetValue(MaintenanceClients.NormalizeName(CellText(cell, false).Trim('*', ':', ' ')), out var column))
                        positions.TryAdd(column, cell.Address.ColumnNumber);
                if (Columns.Select((c, index) => (c.Required, index)).All(c => !c.Required || positions.ContainsKey(c.index)))
                    return (row.RowNumber(), positions);
                if (positions.Count > best.Count) best = positions;
            }
            var missing = Columns.Where((c, index) => c.Required && !best.ContainsKey(index)).Select(c => c.Header);
            throw new InvalidOperationException($"أعمدة مطلوبة غير موجودة في الملف: {string.Join("، ", missing)} — استخدم قالب البنود");
        }

        /// <summary>نص الخلية؛ والرقم بقيمته كاملة لا كما يعرضه التنسيق (1,234.57 المعروضة قد تكون 1234.5678)</summary>
        private static string CellText(IXLCell cell, bool number)
        {
            var value = cell.HasFormula ? cell.CachedValue : cell.Value;
            if (value.IsBlank) return string.Empty;
            if (value.IsError) return value.GetError().ToString();
            if (value.IsNumber && (number || cell.HasFormula))
            {
                var d = value.GetNumber();
                return Math.Abs(d) < 1e20 ? ((decimal)d).ToString(CultureInfo.InvariantCulture) : d.ToString("R", CultureInfo.InvariantCulture);
            }
            return (value.IsText ? value.GetText() : cell.GetFormattedString()).Trim();
        }
    }
}
