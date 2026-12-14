namespace Domain.Entities.Vacations
{
    /// <summary>محتوى المرفق (يُقرأ فقط عند فتحه أو تنزيله)</summary>
    public class VacationAttachmentContent
    {
        public int AttachmentId { get; set; }
        public byte[] Data { get; set; } = [];
    }
}
