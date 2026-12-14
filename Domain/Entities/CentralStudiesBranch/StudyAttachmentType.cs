namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>نوع مرفق (كتاب، مخطط، صورة موقع…)</summary>
    public class StudyAttachmentType
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
