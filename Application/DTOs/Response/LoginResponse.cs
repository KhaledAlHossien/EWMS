using System;
using System.Collections.Generic;
using System.Text;

namespace Application.DTOs.Response
{
    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int? BranchId { get; set; }
        public int? DepartmentId { get; set; }
        public int? OfficeId { get; set; }
        public List<string> Permissions { get; set; } = new();
        /// <summary>رسالة ترحيبية عشوائية من المفعّلة (إعدادات النظام) تعرضها الواجهة كإشعار منبثق، أو null</summary>
        public LoginWelcomeDto? Welcome { get; set; }
    }
}
