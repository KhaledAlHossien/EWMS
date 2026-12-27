namespace Infrastructure.Files
{
    /// <summary>عمود في ملفات Excel للإشراف: عنوانه في القالب، وعرضه، وأسماؤه المقبولة في الاستيراد (ومنها عنوانه)</summary>
    /// <param name="IsNumber">رقمه يُقرأ بقيمته كاملة لا كما يعرضه التنسيق</param>
    internal sealed record SupervisionSheetColumn(string Header, bool Required, bool IsNumber, double Width, params string[] Names);
}
