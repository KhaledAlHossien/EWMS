using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision
{
    /// <summary>الأسماء العربية لقيم الإشراف (مصدر واحد للـ DTO والإشعارات والسجل والقوائم)</summary>
    public static partial class SupervisionRules
    {
        public static string Name(SupervisionCurrency v) => v switch
        {
            SupervisionCurrency.Usd => "دولار أمريكي",
            SupervisionCurrency.Syp => "ليرة سورية",
            _ => v.ToString()
        };

        public static string Name(SupervisionProjectStatus v) => v switch
        {
            SupervisionProjectStatus.Running => "جارٍ",
            SupervisionProjectStatus.Suspended => "معلّق",
            SupervisionProjectStatus.Completed => "مكتمل",
            SupervisionProjectStatus.Cancelled => "ملغى",
            _ => v.ToString()
        };

        public static string Name(SupervisionContractorKind v) => v switch
        {
            SupervisionContractorKind.Contractor => "مقاول",
            SupervisionContractorKind.Consultant => "استشاري",
            SupervisionContractorKind.Supplier => "مزوّد",
            _ => v.ToString()
        };

        public static string Name(SupervisionContractorStatus v) => v switch
        {
            SupervisionContractorStatus.Active => "نشط",
            SupervisionContractorStatus.Suspended => "موقوف",
            SupervisionContractorStatus.Banned => "محروم من التعاقد",
            _ => v.ToString()
        };

        public static string Name(SupervisionContractStatus v) => v switch
        {
            SupervisionContractStatus.Preparing => "قيد الإعداد",
            SupervisionContractStatus.AwaitingCertification => "موقّع بانتظار التصديق",
            SupervisionContractStatus.AwaitingCommencement => "مصدَّق بانتظار المباشرة",
            SupervisionContractStatus.Running => "قيد التنفيذ",
            SupervisionContractStatus.WorksEnded => "انتهت الأعمال",
            SupervisionContractStatus.ProvisionallyAccepted => "مستلم مؤقتاً (ضمان)",
            SupervisionContractStatus.FinallyAccepted => "مستلم نهائياً",
            SupervisionContractStatus.Terminated => "مفسوخ",
            SupervisionContractStatus.Cancelled => "ملغى",
            _ => v.ToString()
        };

        public static string Name(SupervisionGuaranteeKind v) => v switch
        {
            SupervisionGuaranteeKind.Initial => "تأمين أولي",
            SupervisionGuaranteeKind.Final => "تأمين نهائي",
            _ => v.ToString()
        };

        public static string Name(SupervisionGuaranteeForm v) => v switch
        {
            SupervisionGuaranteeForm.BankGuarantee => "كفالة مصرفية",
            SupervisionGuaranteeForm.CertifiedCheque => "شيك مصدق",
            SupervisionGuaranteeForm.Cash => "نقدي",
            SupervisionGuaranteeForm.Exemption => "إعفاء",
            _ => v.ToString()
        };

        public static string Name(SupervisionGuaranteeStatus v) => v switch
        {
            SupervisionGuaranteeStatus.Held => "محجوز",
            SupervisionGuaranteeStatus.Released => "مفرج عنه",
            SupervisionGuaranteeStatus.Forfeited => "مصادر",
            _ => v.ToString()
        };

        public static string Name(SupervisionAttachmentKind v) => v switch
        {
            SupervisionAttachmentKind.SignedDocument => "صورة الوثيقة الموقّعة",
            SupervisionAttachmentKind.FieldPhoto => "صورة ميدانية",
            SupervisionAttachmentKind.Letter => "كتاب",
            SupervisionAttachmentKind.Other => "ملف آخر",
            _ => v.ToString()
        };

        public static string Name(SupervisionEntityType v) => v switch
        {
            SupervisionEntityType.Project => "مشروع إشراف",
            SupervisionEntityType.Contract => "عقد",
            SupervisionEntityType.Contractor => "مقاول",
            SupervisionEntityType.Guarantee => "كفالة",
            SupervisionEntityType.Boq => "جدول كميات",
            SupervisionEntityType.Attachment => "مرفق",
            SupervisionEntityType.Settings => "إعدادات الإشراف",
            SupervisionEntityType.ExecutingBranch => "فرع تنفيذي",
            _ => v.ToString()
        };

        public static string Name(SupervisionLogAction v) => v switch
        {
            SupervisionLogAction.Created => "إنشاء",
            SupervisionLogAction.Edited => "تعديل",
            SupervisionLogAction.Submitted => "إرسال للتوقيع",
            SupervisionLogAction.Approved => "اعتماد",
            SupervisionLogAction.Rejected => "رفض",
            SupervisionLogAction.Cancelled => "إلغاء",
            SupervisionLogAction.Closed => "إغلاق",
            SupervisionLogAction.Deleted => "حذف",
            SupervisionLogAction.Imported => "استيراد",
            SupervisionLogAction.GuaranteeDecided => "إفراج أو مصادرة",
            SupervisionLogAction.StatusChanged => "تغيير الحالة",
            _ => v.ToString()
        };
    }
}
