namespace Domain.Enums.AssignedTasks
{
    public enum AssignedTaskActivityType
    {
        Created = 1,
        StatusChanged = 2,
        Comment = 3,
        Delegated = 4,   // أُسندت منها مهمة فرعية لجهة أدنى
        Edited = 5,
        Attached = 6,          // أُرفق ملف
        AttachmentRemoved = 7, // حُذف مرفق
        Claimed = 8,           // «أتولّى هذه المهمة»
        Released = 9           // تخلّى عن توليها
    }
}
