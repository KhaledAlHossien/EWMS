namespace Domain.Entities.AssignedTasks
{
    /// <summary>محتوى المرفق (يُقرأ فقط عند فتحه أو تنزيله)</summary>
    public class AssignedTaskAttachmentContent
    {
        public int AttachmentId { get; set; }
        public byte[] Data { get; set; } = [];
    }
}
