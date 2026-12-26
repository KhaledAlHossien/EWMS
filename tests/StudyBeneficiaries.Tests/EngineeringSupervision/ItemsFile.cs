using ClosedXML.Excel;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>ملفات Excel صغيرة لاختبارات البنود</summary>
internal static class ItemsFile
{
    public static readonly object?[] Header = ["كود البند", "الباب", "وصف البند", "الوحدة", "الكمية", "السعر الإفرادي"];

    /// <summary>سطر عناوين القالب ثم الأسطر كما هي</summary>
    public static MemoryStream With(params object?[][] rows) => Of([Header, .. rows]);

    public static MemoryStream Of(params object?[][] rows)
    {
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add("ورقة1");
        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < rows[r].Length; c++)
                if (rows[r][c] is object value) sheet.Cell(r + 1, c + 1).Value = XLCellValue.FromObject(value);
        return Save(book);
    }

    public static MemoryStream Save(XLWorkbook book)
    {
        var stream = new MemoryStream();
        book.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}
