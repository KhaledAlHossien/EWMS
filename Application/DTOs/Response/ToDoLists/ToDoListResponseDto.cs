namespace Application.DTOs.Response.ToDoLists
{
    public class ToDoListResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public bool IsPinned { get; set; }
        public bool IsArchived { get; set; }

        public int ItemsTotal { get; set; }
        public int ItemsDone { get; set; }
        /// <summary>غير المنجزة التي تجاوزت موعدها</summary>
        public int ItemsOverdue { get; set; }
        /// <summary>أقرب موعد بين البنود غير المنجزة</summary>
        public DateTime? NextDueDate { get; set; }
        /// <summary>البنود مرتبة — تأتي في Get/{id} وعمليات البنود فقط، وفارغة في GetAll (الأعداد تكفي)</summary>
        public List<ToDoItemResponseDto> Items { get; set; } = [];
    }
}
