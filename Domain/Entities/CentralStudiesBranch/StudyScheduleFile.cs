using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// ملف من الجدول الزمني لتنفيذ المشروع: واحد لكل نوع (PDF، XML) — الاستبدال يحدّث السطر نفسه، والملف القديم يحذفه
    /// منظّف المجلد (لا يشير إليه سطر). المحتوى في مجلد المرفقات (studies/projects/{id}) كمرفقات الدراسات، أيّاً كان FileStorage:Mode.
    /// </summary>
    public class StudyScheduleFile
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        public StudyScheduleFileKind Kind { get; set; }

        public string FileName { get; set; } = string.Empty;
        /// <summary>يُكشف من محتوى الملف لا من امتداده</summary>
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string StorageKey { get; set; } = string.Empty;

        public int UploadedByUserId { get; set; }
        public User UploadedBy { get; set; } = null!;
        public DateTime UploadedAt { get; set; }
    }
}
