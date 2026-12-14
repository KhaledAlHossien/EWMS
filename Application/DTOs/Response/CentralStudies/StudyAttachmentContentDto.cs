namespace Application.DTOs.Response.CentralStudies
{
    public record StudyAttachmentContentDto(string FileName, string ContentType, Stream Content, bool Previewable);
}
