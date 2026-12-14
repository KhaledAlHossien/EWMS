using Domain.Entities.Organization;
using Domain.Enums.CentralStudiesBranch;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// فرع دراسة: المركزية (0) والأفرع الجغرافية (الشمالية 1، الجنوبية 2، الوسطى 3، الغربية 4، الشرقية 5).
    /// ليست فروعاً في النظام: كلها تتبع فرع الدراسات (BranchId) الذي يبقى حدّ الصلاحيات، والطلب يختار واحداً منها.
    /// Code يدخل في كود المشروع، وTrack يحدد مسار الدراسة. لا يتغير الرمز ولا المسار بعد استعماله في طلب.
    /// </summary>
    public class StudyBranch
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public StudyTrack Track { get; set; }
        public bool IsActive { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
