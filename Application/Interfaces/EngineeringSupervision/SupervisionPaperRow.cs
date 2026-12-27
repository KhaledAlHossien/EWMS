namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>ورقة يُشار إليها في وثيقة أخرى: رقم ورقتها وإلا رقم النظام، وتاريخها</summary>
    public sealed record SupervisionPaperRow(string Number, DateTime Date);
}
