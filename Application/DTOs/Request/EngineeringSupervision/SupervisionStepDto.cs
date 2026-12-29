namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>خطوة بلا بيانات (اعتماد، بدء الفتح، فتح المالي): الإصدار الذي رآه المستخدم وحده</summary>
    public class SupervisionStepDto
    {
        public byte[]? RowVersion { get; set; }
    }
}
