namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>ملف للعرض أو التنزيل: من مجلد المرفقات تدفقاً، أو Excel مكتوب الآن</summary>
    public record SupervisionFileDto(string FileName, string ContentType, Stream Content, bool Previewable)
    {
        /// <summary>كود المشروع قد يحوي «/»: تُستبدل محارف لا يقبلها اسم ملف</summary>
        public static SupervisionFileDto Excel(string fileName, byte[] content) =>
            new(string.Concat(fileName.Select(c => "\\/:*?\"<>|".Contains(c) ? '-' : c)),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", new MemoryStream(content, writable: false), false);
    }
}
