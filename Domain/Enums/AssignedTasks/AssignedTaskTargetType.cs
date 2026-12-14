namespace Domain.Enums.AssignedTasks
{
    /// <summary>
    /// الجهة المُسندة إليها المهمة (نزولاً في الهيكل):
    /// رئيس الفرع ← قسم، رئيس القسم ← مكتب، رئيس المكتب ← موظف.
    /// مهمة القسم يتولاها رئيس القسم، ومهمة المكتب يتولاها رئيس المكتب.
    /// </summary>
    public enum AssignedTaskTargetType
    {
        Department = 1,
        Office = 2,
        User = 3
    }
}
