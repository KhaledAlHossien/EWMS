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
            SupervisionEntityType.Document => "وثيقة",
            _ => v.ToString()
        };

        public static string Name(SupervisionDocumentKind v) => v switch
        {
            SupervisionDocumentKind.ExecutionCommittee => "قرار تشكيل لجنة التنفيذ",
            SupervisionDocumentKind.SiteReceipt => "محضر استلام الموقع من الجهة المالكة",
            SupervisionDocumentKind.Commencement => "محضر تسليم الموقع وأمر المباشرة",
            SupervisionDocumentKind.FieldVisit => "تقرير زيارة ميدانية",
            SupervisionDocumentKind.QuantityReport => "محضر حصر الكميات",
            SupervisionDocumentKind.MaterialReport => "تقرير مطابقة المواد",
            SupervisionDocumentKind.EndOfWorks => "كتاب انتهاء الأعمال",
            SupervisionDocumentKind.AreaBook => "دفتر المساحة",
            SupervisionDocumentKind.DailyReport => "تقرير يومي",
            SupervisionDocumentKind.MeetingMinutes => "محضر اجتماع",
            SupervisionDocumentKind.OtherPaper => "كتاب أو وثيقة أخرى",
            _ => v.ToString()
        };

        public static string Name(SupervisionDocumentSource v) => v switch
        {
            SupervisionDocumentSource.Administration => "من الإدارة",
            SupervisionDocumentSource.ExecutingBranch => "وارد من الفرع التنفيذي",
            _ => v.ToString()
        };

        public static string Name(SupervisionDocumentStatus v) => v switch
        {
            SupervisionDocumentStatus.Draft => "مسودة",
            SupervisionDocumentStatus.Archived => "مؤرشفة",
            SupervisionDocumentStatus.Cancelled => "ملغاة",
            _ => v.ToString()
        };

        public static string Name(SupervisionCommitteeRole v) => v switch
        {
            SupervisionCommitteeRole.Chairman => "رئيس اللجنة",
            SupervisionCommitteeRole.Member => "عضو",
            _ => v.ToString()
        };

        public static string Name(SupervisionVisitType v) => v switch
        {
            SupervisionVisitType.Periodic => "دورية",
            SupervisionVisitType.Final => "نهائية",
            SupervisionVisitType.Emergency => "طارئة",
            _ => v.ToString()
        };

        public static string Name(SupervisionVisitState v) => v switch
        {
            SupervisionVisitState.Planned => "مخططة",
            SupervisionVisitState.AwaitingResults => "تنتظر النتائج",
            SupervisionVisitState.AwaitingArchive => "تنتظر الأرشفة",
            SupervisionVisitState.Archived => "مؤرشفة",
            SupervisionVisitState.Cancelled => "ملغاة",
            _ => v.ToString()
        };

        public static string Name(SupervisionCheckResult v) => v switch
        {
            SupervisionCheckResult.Conforming => "مطابق",
            SupervisionCheckResult.NonConforming => "غير مطابق",
            SupervisionCheckResult.NeedsTest => "يلزم فحص",
            _ => v.ToString()
        };

        public static string Name(SupervisionFindingPriority v) => v switch
        {
            SupervisionFindingPriority.Urgent => "عاجلة",
            SupervisionFindingPriority.Normal => "عادية",
            _ => v.ToString()
        };

        public static string Name(SupervisionFindingStatus v) => v switch
        {
            SupervisionFindingStatus.Open => "مفتوحة",
            SupervisionFindingStatus.Closed => "مغلقة",
            _ => v.ToString()
        };

        public static string Name(SupervisionFollowUpResult v) => v switch
        {
            SupervisionFollowUpResult.Closed => "مغلقة",
            SupervisionFollowUpResult.Continues => "متابعة مطلوبة",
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
            SupervisionLogAction.Archived => "أرشفة",
            _ => v.ToString()
        };
    }
}
