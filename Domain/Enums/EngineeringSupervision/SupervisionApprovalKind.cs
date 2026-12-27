namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>ما يمثّله سطر التوقيع على الوثيقة</summary>
    public enum SupervisionApprovalKind
    {
        Position = 1,     // توقيع إلكتروني بالمنصب (رئيس فرع أو قسم): بصلاحية
        Membership = 2,   // توقيع إلكتروني بالعضوية: العضو المسمّى نفسه وحده
        PaperName = 3     // اسم مكتوب على الورق، بلا توقيع إلكتروني
    }
}
