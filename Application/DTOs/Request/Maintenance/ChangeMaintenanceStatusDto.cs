namespace Application.DTOs.Request.Maintenance
{
    /// <summary>تغيير حالة الطلب فقط (السحب والإفلات في لوحة الحالات)</summary>
    public class ChangeMaintenanceStatusDto
    {
        public int StatusId { get; set; }
    }
}
