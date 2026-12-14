using Domain.Entities.Identity;
using Domain.Enums.AssignedTasks;

namespace Domain.Entities.AssignedTasks
{
    /// <summary>
    /// مهمة دورية: قالب + جهة + جدول (يومي/أسبوعي/شهري). يُنشئ العامل الخلفي مهمة جديدة في كل موعد بصلاحيات صاحبها وقتها،
    /// وإن تعذّر الإنشاء (فقد صلاحيته أو حُذفت الجهة…) تتوقف ويُبلَّغ صاحبها بالسبب. الفائت لا يُعوَّض (مهمة واحدة عند الاستئناف).
    /// </summary>
    public class AssignedTaskRecurrence
    {
        public int Id { get; set; }
        public int OwnerUserId { get; set; }
        public User OwnerUser { get; set; } = null!;
        public int TemplateId { get; set; }
        public AssignedTaskTemplate Template { get; set; } = null!;

        public AssignedTaskTargetType TargetType { get; set; }
        /// <summary>معرّف القسم أو المكتب أو الموظف حسب TargetType (بلا مفتاح أجنبي: حذف الجهة يوقف التكرار برسالة)</summary>
        public int TargetId { get; set; }

        public TaskRecurrenceFrequency Frequency { get; set; }
        public int? DayOfWeek { get; set; }     // 0 = الأحد … 6 = السبت (أسبوعي)
        public int? DayOfMonth { get; set; }    // 1–31، ويُقصّ لآخر يوم في الشهر (شهري)
        /// <summary>مدة التسليم من يوم الإنشاء (null = تُؤخذ من القالب)</summary>
        public int? DueAfterDays { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? NextRunDate { get; set; }
        public DateTime? LastRunAt { get; set; }
        public int? LastTaskId { get; set; }
        public string? LastError { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
