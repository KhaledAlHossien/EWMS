namespace Domain.Enums.MapLayers
{
    /// <summary>نوع حقل في طبقة خريطة (يحدد التحقق وطريقة الإدخال والعرض)</summary>
    public enum MapFieldType
    {
        Text = 1,       // نص قصير (حتى 500 حرف)
        LongText = 2,   // نص طويل (حتى 4000 حرف)
        Number = 3,
        Date = 4,       // يوم فقط yyyy-MM-dd
        Select = 5,     // قائمة اختيار من Options
        YesNo = 6,
        Files = 7       // ملفات مرفوعة (MapEntryFile) — الصيغ والعدد والحجم من إعدادات الحقل
    }
}
