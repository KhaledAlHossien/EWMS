namespace Application.Features.CentralStudies
{
    /// <summary>مستوى ما يراه المستخدم من تفاصيل مشروع (الأوسع أولاً)</summary>
    public enum StudyViewLevel
    {
        /// <summary>كل شيء (ViewFullStudyProject، أو مدير المشروع، أو مدير النظام)</summary>
        Full = 1,
        /// <summary>مهام قسمه ومراحله وفريقه (ViewDepartmentStudyTasks)</summary>
        Department = 2,
        /// <summary>مهام مكتبه وموظفيه وفريق مكتبه (ViewOfficeStudyTasks)</summary>
        Office = 3,
        /// <summary>مهامه فقط (المسندة إليه أو إلى مكتبه أو قسمه) وزملاء مكتبه</summary>
        Mine = 4
    }
}
