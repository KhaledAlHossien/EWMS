namespace Application.Interfaces.DeviceInventory
{
    /// <summary>ملفات Excel لتوثيق الأجهزة (ClosedXML في Infrastructure)</summary>
    public interface IDeviceSpreadsheet
    {
        /// <summary>تصدير التركيبات — بلا كلمات السر أبداً</summary>
        byte[] ExportInstallations(IEnumerable<InstallationRow> rows);
        /// <summary>قالب الاستيراد: الأعمدة بالترتيب مع سطر مثال وورقة تعليمات</summary>
        byte[] ImportTemplate();
        /// <summary>يقرأ أسطر ورقة التركيبات (يتخطى الفارغة) — InvalidOperationException برسالة عربية إن لم يُقرأ الملف</summary>
        List<InstallationSheetRow> ReadInstallations(Stream file, int maxRows);
    }
}
