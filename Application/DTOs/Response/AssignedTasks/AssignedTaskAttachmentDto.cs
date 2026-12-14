namespace Application.DTOs.Response.AssignedTasks
{
    public class AssignedTaskAttachmentDto
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public int Size { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        /// <summary>يحذفه من رفعه أو المُسنِد، قبل «تم التنفيذ»</summary>
        public bool CanDelete { get; set; }
    }
}
