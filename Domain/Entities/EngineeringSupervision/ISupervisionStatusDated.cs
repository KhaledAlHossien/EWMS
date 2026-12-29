namespace Domain.Entities.EngineeringSupervision
{
    /// <summary>
    /// سجل يُعرف منذ متى هو في حالته: يكتبه المستودع مع كل تغيير حالة (SupervisionRepositoryBase)، ومنه أيام الانتظار في لوحة
    /// التعاقد وتاريخ الفشل والإلغاء والفسخ في المؤشرات
    /// </summary>
    public interface ISupervisionStatusDated
    {
        DateTime StatusSince { get; set; }
        DateTime CreatedAt { get; }
    }
}
