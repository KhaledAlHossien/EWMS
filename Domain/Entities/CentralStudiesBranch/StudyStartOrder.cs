using Domain.Entities.Identity;
using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// أمر بدء دراسة مشروع (PIO) — واحد لكل سلسلة دراسة؛ يصدر من معاملة ديوان معتمدة بقرار موافقة مركزي
    /// (DiwanTransactionId؛ الأوامر الأقدم من معاملات الديوان بلا معاملة).
    /// يوقّعه رئيس القسم المختص ثم رئيس الفرع. الكوادر المخصصة: عدد من كل اختصاص، بلا أسماء (Staff، 2026-12-15).
    /// </summary>
    public class StudyStartOrder : IStudyDocument
    {
        public int Id { get; set; }

        public int ResponseId { get; set; }
        public StudyAssignmentResponse Response { get; set; } = null!;
        public int? DiwanTransactionId { get; set; }
        public StudyDiwanTransaction? DiwanTransaction { get; set; }

        public int CompetentDepartmentId { get; set; }
        public Department CompetentDepartment { get; set; } = null!;

        /// <summary>
        /// مدير المشروع واحد من اثنين بالضبط (2026-12-12، قيد CHECK): موظف في النظام (ProjectManagerUserId) أو اسم من خارج النظام
        /// (ExternalManagerName: استشاري أو مندوب الجهة المستفيدة بلا حساب). المدير من خارج النظام لا يرى ولا يُشعَر بشيء بصفته مديراً.
        /// </summary>
        public int? ProjectManagerUserId { get; set; }
        public User? ProjectManager { get; set; }
        public string? ExternalManagerName { get; set; }

        public int CreatedByUserId { get; set; }
        public User CreatedBy { get; set; } = null!;

        public string OrderNumber { get; set; } = string.Empty;   // PIO-26-0001
        public DateTime OrderDate { get; set; }
        public DateTime StudyStartDate { get; set; }
        public DateTime StudyDeadline { get; set; }
        /// <summary>اسم المشروع الذي يُنشأ به تلقائياً عند اعتماد الأمر (2026-12-20)؛ null في الأوامر الأقدم</summary>
        public string? ProjectName { get; set; }

        public StudyDocumentStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public byte[] RowVersion { get; set; } = [];

        public List<StartOrderStaff> Staff { get; set; } = [];
        public List<StartOrderResource> Resources { get; set; } = [];

        public StudyProject? Project { get; set; }
    }
}
