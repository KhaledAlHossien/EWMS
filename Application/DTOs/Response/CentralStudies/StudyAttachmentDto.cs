namespace Application.DTOs.Response.CentralStudies
{
    public class StudyAttachmentDto
    {
        public int Id { get; set; }
        public int OwnerType { get; set; }
        public int OwnerId { get; set; }
        public int AttachmentTypeId { get; set; }
        public string AttachmentTypeName { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        /// <summary>بالبايت</summary>
        public long Size { get; set; }
        public bool Previewable { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public bool CanDelete { get; set; }
    }
}
