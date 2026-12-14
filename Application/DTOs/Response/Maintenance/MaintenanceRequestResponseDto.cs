namespace Application.DTOs.Response.Maintenance
{
    public class MaintenanceRequestResponseDto
    {
        public int Id { get; set; }

        /// <summary>الرقم المعروض: MR-2026-00125</summary>
        public string Number { get; set; } = string.Empty;

        // ما يستطيعه المستخدم الحالي على هذا السجل (النطاق فقط — الصلاحية تُفحص بالـ Policy)
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public bool CanAssign { get; set; }
        public bool CanChangeStatus { get; set; }
        public bool CanRequestTransfer { get; set; }

        public int UserId { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;

        public int? ClientUserId { get; set; }
        /// <summary>قسم العميل الموظف حالياً (فارغ للعميل الخارجي)</summary>
        public string ClientDepartmentName { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public string ClientPhone { get; set; } = string.Empty;

        // بيانات الجهاز (من DeviceMaintenance) — مسطّحة هنا حتى تعرضها القوائم والطباعة دون طلب إضافي
        public int DeviceMaintenanceId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public int DeviceTypeId { get; set; }
        public string DeviceTypeName { get; set; } = string.Empty;
        public int DamageTypeId { get; set; }
        public string DamageTypeName { get; set; } = string.Empty;
        public int DeviceCompanyId { get; set; }
        public string DeviceCompanyName { get; set; } = string.Empty;

        public string Model { get; set; } = string.Empty;
        public string Accessories { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public int MaintenanceRequestStatusId { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string StatusColor { get; set; } = string.Empty;
        /// <summary>مرحلة الحالة الحالية، والطلب مُغلق في «مُسلَّم» و«غير قابل للصيانة» (لا تعديل ولا تغيير حالة ولا نقل)</summary>
        public int StatusStage { get; set; }
        public bool IsClosed { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
