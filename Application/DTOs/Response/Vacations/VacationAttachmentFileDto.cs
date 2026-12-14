namespace Application.DTOs.Response.Vacations
{
    /// <summary>محتوى مرفق للعرض أو التنزيل</summary>
    public record VacationAttachmentFileDto(string FileName, string ContentType, Stream Content);
}
