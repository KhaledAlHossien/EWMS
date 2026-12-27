namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>إجراء بلا بيانات (أرشفة وثيقة): نسخة السجل التي رآها المستخدم</summary>
    public class SupervisionVersionDto
    {
        public byte[]? RowVersion { get; set; }
    }
}
