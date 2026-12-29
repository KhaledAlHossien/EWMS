using Domain.Enums.EngineeringSupervision;

namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>بند في قائمة تحقق: متطلبات المقاول (9 بنود) أو توقيع العقد (10 بنود) من نماذجهم. بند موقوف يبقى في الإجابات السابقة</summary>
    public class SupervisionChecklistItem
    {
        public int Id { get; set; }

        public SupervisionChecklist List { get; set; }
        public string Text { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
    }
}
