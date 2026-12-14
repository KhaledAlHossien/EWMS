namespace Domain.Enums.AssignedTasks
{
    /// <summary>حالة المهمة المُسندة (أعمدة لوحة المهام)</summary>
    public enum AssignedTaskStatus
    {
        Todo = 1,        // لم تُنفَّذ
        InProgress = 2,  // قيد التنفيذ
        Done = 3,        // تم التنفيذ (يعتمده المُسنِد)
        InReview = 4     // بانتظار مراجعة المُسنِد (أُضيفت بعد Done فبقيت الأرقام القديمة كما هي)
    }
}
