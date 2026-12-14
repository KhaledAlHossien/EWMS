namespace Application.DTOs.Request.Maintenance
{
    public class MaintenanceRequestStatusRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#FFFFFF";
        /// <summary>المرحلة الثابتة (MaintenanceStage): 1 جديد، 2 قيد العمل، 3 جاهز، 4 مُسلَّم، 5 غير قابل للصيانة</summary>
        public int Stage { get; set; } = 2;
    }
}
