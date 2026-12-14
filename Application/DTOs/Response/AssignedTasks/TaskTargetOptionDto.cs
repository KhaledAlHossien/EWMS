namespace Application.DTOs.Response.AssignedTasks
{
    /// <summary>جهة يمكن للمستخدم الحالي إسناد مهمة إليها</summary>
    public class TaskTargetOptionDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string HeadNames { get; set; } = string.Empty; // من سيتولاها (رئيس القسم/المكتب)
    }
}
