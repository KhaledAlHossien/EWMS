using Domain.Entities.Organization;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// فرع تنفيذي: اسم في قائمة يختار منها مشروع الإشراف. لا حسابات له ولا صلاحيات (قرار المستخدم 2026-12-26):
    /// المتابعة من داخل الإدارة وحدها.
    /// </summary>
    public class SupervisionExecutingBranch
    {
        public int Id { get; set; }

        /// <summary>فرع الإشراف صاحب القائمة</summary>
        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        /// <summary>فريد داخل فرع الإشراف</summary>
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
