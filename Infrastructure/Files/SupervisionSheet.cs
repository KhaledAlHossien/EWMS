using System.Globalization;
using System.Text.RegularExpressions;
using Application.Features.Maintenance;
using ClosedXML.Excel;

namespace Infrastructure.Files
{
    /// <summary>
    /// ما تتشاركه ملفات Excel للإشراف (البنود، كميات الحصر، مواد المستودع): شكل الورقة، والقراءة. سطر العناوين يُعرف بأسمائه لا
    /// بموضعه (قد تسبقه أسطر عنوان)، والعمود يُقبل بأكثر من اسم.
    /// </summary>
    internal static partial class SupervisionSheet
    {
        /// <summary>سطر يبدأ به لا يُستورد</summary>
        public const string ExampleMark = "مثال — احذف هذا السطر";
        /// <summary>سطر العناوين يُبحث عنه في أول هذا العدد من الأسطر</summary>
        private const int HeaderSearchRows = 20;

        // ════════════════════ الكتابة ════════════════════

        public static IXLWorksheet Add(XLWorkbook workbook, string name, SupervisionSheetColumn[] columns, int headerRow)
        {
            var sheet = workbook.Worksheets.Add(name);
            sheet.RightToLeft = true;
            for (var c = 0; c < columns.Length; c++)
            {
                sheet.Cell(headerRow, c + 1).Value = columns[c].Header;
                sheet.Column(c + 1).Width = columns[c].Width;
            }
            StyleHeader(sheet.Range(headerRow, 1, headerRow, columns.Length));
            sheet.SheetView.FreezeRows(headerRow);
            return sheet;
        }

        public static void StyleHeader(IXLRange header)
        {
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8F0EA");
            header.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            header.Style.Alignment.WrapText = true;
        }

        /// <summary>عناوين الأعمدة المطلوبة بالأحمر</summary>
        public static void MarkRequired(IXLWorksheet sheet, SupervisionSheetColumn[] columns, int headerRow)
        {
            for (var c = 0; c < columns.Length; c++)
                if (columns[c].Required) sheet.Cell(headerRow, c + 1).Style.Font.FontColor = XLColor.FromHtml("#B42318");
        }

        public static void Title(IXLWorksheet sheet, string title)
        {
            sheet.Cell(1, 1).Value = title;
            sheet.Cell(1, 1).Style.Font.Bold = true;
            sheet.Cell(1, 1).Style.Font.FontSize = 13;
        }

        /// <summary>نص كما هو: «1.10» لا يصير 1.1</summary>
        public static void Text(IXLCell cell, string? text)
        {
            cell.Style.NumberFormat.Format = "@";
            if (!string.IsNullOrEmpty(text)) cell.SetValue(text);
        }

        /// <summary>كود البند ووصفه ووحدته في أول ثلاثة أعمدة</summary>
        /// <returns>العمود التالي</returns>
        public static int Item(IXLWorksheet sheet, int row, string code, string description, string unit)
        {
            Text(sheet.Cell(row, 1), code);
            Text(sheet.Cell(row, 2), description);
            sheet.Cell(row, 2).Style.Alignment.WrapText = true;
            Text(sheet.Cell(row, 3), unit);
            return 4;
        }

        /// <summary>أعمدة للاطلاع بعد أعمدة القالب: لا تُستورد</summary>
        public static void Information(IXLWorksheet sheet, int headerRow, int afterColumn, params string[] titles)
        {
            for (var i = 0; i < titles.Length; i++)
            {
                sheet.Cell(headerRow, afterColumn + 1 + i).Value = titles[i];
                sheet.Column(afterColumn + 1 + i).Width = 16;
            }
            StyleHeader(sheet.Range(headerRow, afterColumn + 1, headerRow, afterColumn + titles.Length));
        }

        public static void Quantity(IXLCell cell, decimal? value) => Number(cell, value, "#,##0.###");

        public static void Money(IXLCell cell, decimal? value) => Number(cell, value, "#,##0.00");

        private static void Number(IXLCell cell, decimal? value, string format)
        {
            cell.Style.NumberFormat.Format = format;
            if (value is decimal number) cell.Value = number;
        }

        /// <summary>عمود محسوب (معادلة) لا يُستورد</summary>
        public static void Formula(IXLCell cell, string formula, string format)
        {
            cell.FormulaA1 = formula;
            cell.Style.NumberFormat.Format = format;
        }

        public static void Landscape(IXLWorksheet sheet, int headerRow)
        {
            sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
            sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            sheet.PageSetup.FitToPages(1, 0);
            sheet.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);
        }

        public static void Help(XLWorkbook workbook, params string[] lines)
        {
            var help = workbook.Worksheets.Add("تعليمات");
            help.RightToLeft = true;
            for (var i = 0; i < lines.Length; i++) help.Cell(i + 1, 1).Value = lines[i];
            help.Cell(1, 1).Style.Font.Bold = true;
            help.Column(1).Width = 120;
        }

        public static byte[] Save(XLWorkbook workbook)
        {
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        // ════════════════════ القراءة ════════════════════

        /// <summary>
        /// أسطر الورقة تحت سطر عناوينها، بنص كل عمود من <paramref name="columns"/> بترتيبه. يُتجاوز سطر المثال، وسطر بلا أي قيمة
        /// في أعمدتنا (تنسيق أو معادلة فقط).
        /// </summary>
        /// <param name="template">اسم القالب في رسائل الخطأ</param>
        public static List<T> Read<T>(Stream file, string sheetName, string template, SupervisionSheetColumn[] columns, int maxRows, Func<int, string[], T> map)
        {
            XLWorkbook workbook;
            try { workbook = new XLWorkbook(file); }
            catch (Exception) { throw new InvalidOperationException($"تعذّرت قراءة الملف — ارفع ملف Excel بصيغة ‎.xlsx (استخدم {template})"); }

            using (workbook)
            {
                var sheet = workbook.Worksheets.FirstOrDefault(w => w.Name == sheetName) ?? workbook.Worksheet(1);
                if (sheet.FirstRowUsed() == null) throw new InvalidOperationException("الملف فارغ");
                var (headerRow, positions) = FindHeader(sheet, columns, template);

                var rows = new List<T>();
                foreach (var row in sheet.RowsUsed().Where(r => r.RowNumber() > headerRow))
                {
                    var values = columns.Select((c, i) => positions.TryGetValue(i, out var position) ? CellText(row.Cell(position), c.IsNumber) : string.Empty).ToArray();
                    if (values.All(v => v.Length == 0) || values.Any(v => v.StartsWith(ExampleMark, StringComparison.Ordinal))) continue;
                    rows.Add(map(row.RowNumber(), values));
                    if (rows.Count > maxRows) throw new InvalidOperationException($"في الملف أكثر من {maxRows} بند — قسّمه أو احذف ما لا يلزم");
                }
                return rows.Count > 0 ? rows : throw new InvalidOperationException("لا بنود في الملف — اكتبها تحت سطر العناوين");
            }
        }

        /// <summary>أول سطر فيه الأعمدة المطلوبة كلها؛ وإلا رسالة بما ينقص أقرب سطر إلى العناوين</summary>
        private static (int Row, Dictionary<int, int> Positions) FindHeader(IXLWorksheet sheet, SupervisionSheetColumn[] columns, string template)
        {
            var columnByName = columns.SelectMany((c, index) => c.Names.Append(c.Header).Select(name => (Key: Key(name), index)))
                .DistinctBy(x => x.Key).ToDictionary(x => x.Key, x => x.index);
            Dictionary<int, int> best = [];
            foreach (var row in sheet.RowsUsed().Take(HeaderSearchRows))
            {
                var positions = new Dictionary<int, int>();
                foreach (var cell in row.CellsUsed())
                    if (columnByName.TryGetValue(Key(CellText(cell, false)), out var column)) positions.TryAdd(column, cell.Address.ColumnNumber);
                if (columns.Select((c, index) => (c.Required, index)).All(c => !c.Required || positions.ContainsKey(c.index)))
                    return (row.RowNumber(), positions);
                if (positions.Count > best.Count) best = positions;
            }
            var missing = columns.Where((c, index) => c.Required && !best.ContainsKey(index)).Select(c => c.Header);
            throw new InvalidOperationException($"أعمدة مطلوبة غير موجودة في الملف: {string.Join("، ", missing)} — استخدم {template}");
        }

        /// <summary>العنوان بكلماته وحدها: «الكمية المقاسة\n(فريق الإشراف)*» و«الكميه المقاسه فريق الاشراف» واحد</summary>
        private static string Key(string header) => MaintenanceClients.NormalizeName(Symbols().Replace(header, " "));

        [GeneratedRegex(@"[^\p{L}\p{M}\p{N}]+")]
        private static partial Regex Symbols();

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
