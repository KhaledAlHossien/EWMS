namespace Application.DTOs.Response.AssignedTasks
{
    public record TaskAttachmentFileDto(string FileName, string ContentType, Stream Content, bool Previewable);
}
