namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionAttachmentDto
    {
        public int Id { get; set; }
        /// <summary>1 مشروع، 2 عقد، 3 مقاول، 4 كفالة، 9 وثيقة (ومنها الزيارة ومحضر الحصر وتقرير المواد)</summary>
        public int OwnerType { get; set; }
        public int OwnerId { get; set; }
        /// <summary>الملاحظة التي توثّقها صورة في زيارة، ومرجعها</summary>
        public int? FindingId { get; set; }
        public int? FindingRefNumber { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public string? Caption { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        /// <summary>بالبايت</summary>
        public long Size { get; set; }
        /// <summary>يُعرض في الصفحة (PDF والصور)، والباقي يُنزَّل</summary>
        public bool Previewable { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        /// <summary>تعديل النوع والشرح</summary>
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }
}
