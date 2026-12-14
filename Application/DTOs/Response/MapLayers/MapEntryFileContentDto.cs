namespace Application.DTOs.Response.MapLayers
{
    /// <summary>محتوى ملف للتنزيل أو المعاينة</summary>
    public record MapEntryFileContentDto(string FileName, string ContentType, Stream Content, bool Previewable);
}
