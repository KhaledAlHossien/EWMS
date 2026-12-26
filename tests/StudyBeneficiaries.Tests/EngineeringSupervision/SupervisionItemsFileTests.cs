using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using ClosedXML.Excel;
using Infrastructure.Files;
using Xunit;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>ملف البنود: القالب والتصدير والقراءة كما هي، وقراءة الأرقام المكتوبة نصاً</summary>
public sealed class SupervisionItemsFileTests
{
    private readonly SupervisionItemsSpreadsheet _sheets = new();

    private static readonly SupervisionBoqItemDto[] Items =
    [
        new() { Code = "1.10", Section = "مدني", Description = "حفريات", Unit = "م3", Quantity = 125.375m, EstimatedUnitPrice = 4.25m },
        new() { Code = "2", Description = "بيتون مسلح\nعيار 350", Unit = "م3", Quantity = 1000000m }
    ];

    [Fact]
    public void The_template_has_no_rows_until_someone_writes_them()
    {
        var template = _sheets.Template();
        Assert.Contains("لا بنود في الملف", Assert.Throws<InvalidOperationException>(() => _sheets.Read(new MemoryStream(template), 10)).Message);

        // يُملأ القالب نفسه تحت سطر المثال
        using var book = new XLWorkbook(new MemoryStream(template));
        var sheet = book.Worksheet("البنود");
        sheet.Cell(3, 1).Value = "1.20";
        sheet.Cell(3, 3).Value = "بلوك";
        sheet.Cell(3, 4).Value = "م2";
        sheet.Cell(3, 5).Value = 12.5;
        var row = Assert.Single(_sheets.Read(ItemsFile.Save(book), 10));
        Assert.Equal((3, "1.20", "بلوك", "م2", "12.5", ""), (row.Row, row.Code, row.Description, row.Unit, row.Quantity, row.UnitPrice));
    }

    [Fact]
    public void An_exported_boq_reads_back_as_it_was()
    {
        var rows = _sheets.Read(new MemoryStream(_sheets.Export("جدول الكميات", Items, withPrices: true)), 10);
        Assert.Equal(("1.10", "مدني", "حفريات", "م3", "125.375", "4.25"),
            (rows[0].Code, rows[0].Section, rows[0].Description, rows[0].Unit, rows[0].Quantity, rows[0].UnitPrice));
        Assert.Equal(("2", "", "بيتون مسلح\nعيار 350", "1000000", ""), (rows[1].Code, rows[1].Section, rows[1].Description, rows[1].Quantity, rows[1].UnitPrice));

        // للتسعير: عمود السعر فارغ والإجمالي معادلة تُحسب حين يُملأ
        using var pricing = new XLWorkbook(new MemoryStream(_sheets.Export("للتسعير", Items, withPrices: false)));
        var sheet = pricing.Worksheet(1);
        Assert.True(sheet.Cell(4, 6).IsEmpty());
        sheet.Cell(4, 6).Value = 5;
        Assert.Equal(626.88m, (decimal)sheet.Cell(4, 7).Value.GetNumber());   // 125.375 × 5 = 626.875
    }

    [Fact]
    public void The_header_is_found_by_its_names_after_title_rows()
    {
        var rows = _sheets.Read(ItemsFile.Of(
            ["وزارة الأشغال"],
            ["جدول الكميات والأسعار"],
            [],
            ["رقم البند:", "البيان", "الواحده", "الكميات", "سعر الوحدة", "ملاحظات"],
            [7, "دهان", "م2", 40, 3.5, "لا يُقرأ"],
            [null, null, null, null, null, "ملاحظة وحدها"]), 10);
        var row = Assert.Single(rows);
        Assert.Equal((5, "7", "دهان", "م2", "40", "3.5", ""), (row.Row, row.Code, row.Description, row.Unit, row.Quantity, row.UnitPrice, row.Section));
    }

    [Fact]
    public void Formula_cells_are_read_by_their_value()
    {
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add("البنود");
        for (var c = 0; c < ItemsFile.Header.Length; c++) sheet.Cell(1, c + 1).Value = XLCellValue.FromObject(ItemsFile.Header[c]);
        sheet.Cell(2, 1).Value = "1";
        sheet.Cell(2, 3).Value = "بند";
        sheet.Cell(2, 4).Value = "م";
        sheet.Cell(2, 5).FormulaA1 = "2.5*4";
        sheet.Cell(2, 6).FormulaA1 = "100/8";
        var stream = new MemoryStream();
        book.SaveAs(stream, new SaveOptions { EvaluateFormulasBeforeSaving = true });
        stream.Position = 0;
        var row = Assert.Single(_sheets.Read(stream, 10));
        Assert.Equal(("10", "12.5"), (row.Quantity, row.UnitPrice));
    }

    [Fact]
    public void A_wrong_file_is_refused_with_its_reason()
    {
        string Error(Stream file, int max = 10) => Assert.Throws<InvalidOperationException>(() => _sheets.Read(file, max)).Message;

        Assert.Contains("صيغة ‎.xlsx", Error(new MemoryStream("not a workbook"u8.ToArray())));
        Assert.Contains("الملف فارغ", Error(ItemsFile.Of([])));
        Assert.Contains("أعمدة مطلوبة غير موجودة في الملف: الوحدة، الكمية", Error(ItemsFile.Of(["الكود", "الوصف"], ["1", "بند"])));
        Assert.Contains("أكثر من 2 بند", Error(ItemsFile.With(["1", null, "أ", "م", 1], ["2", null, "ب", "م", 1], ["3", null, "ج", "م", 1]), 2));
    }

    [Theory]
    [InlineData("1234.5", 1234.5)]
    [InlineData(" 1,234.5 ", 1234.5)]
    [InlineData("١٬٢٣٤٫٥", 1234.5)]
    [InlineData("۱۲", 12)]
    [InlineData("-3", -3)]
    [InlineData("\u200E15", 15)]
    public void Numbers_written_as_text(string text, double expected)
    {
        Assert.True(SupervisionItemRules.TryNumber(text, out var value));
        Assert.Equal((decimal)expected, value);
    }

    [Theory]
    [InlineData("12,5")]
    [InlineData("1,23,456")]
    [InlineData("عشرة")]
    [InlineData("5 م")]
    [InlineData("1e5")]
    [InlineData("")]
    public void Ambiguous_numbers_are_refused(string text) => Assert.False(SupervisionItemRules.TryNumber(text, out _));

    [Fact]
    public void A_long_fraction_is_rounded_and_reported()
    {
        List<string> errors = [], warnings = [];
        Assert.Equal(1.235m, SupervisionItemRules.ReadQuantity("1.2345", errors, warnings));
        Assert.Equal(2.35m, SupervisionItemRules.ReadPrice("2.345", errors, warnings));
        Assert.Empty(errors);
        Assert.Equal(["الكمية: قُرّب الرقم إلى 1.235", "السعر: قُرّب الرقم إلى 2.35"], warnings);
        Assert.Equal("الأسطر 1، 2، 3، 4، 5، 6، 7، 8 و2 غيرها", SupervisionItemRules.RowsText(Enumerable.Range(1, 10).ToList()));
    }
}
