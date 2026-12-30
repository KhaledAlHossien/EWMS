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
            SupervisionAttachmentKind.Justification => "الدراسة التبريرية لأمر التغيير",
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
            SupervisionEntityType.Tender => "عملية تعاقد",
            SupervisionEntityType.Bid => "عرض مقاول",
            SupervisionEntityType.Complaint => "تظلم",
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
            SupervisionDocumentKind.ChangeOrder => "أمر تغيير",
            SupervisionDocumentKind.ContractAnnex => "ملحق عقد",
            SupervisionDocumentKind.ContractorWarning => "إنذار مقاول",
            SupervisionDocumentKind.PenaltyLetter => "كتاب غرامة التأخير",
            SupervisionDocumentKind.ContractorEvaluation => "بطاقة تقييم المقاول",
            SupervisionDocumentKind.ProvisionalCommittee => "قرار تشكيل لجنة الاستلام المؤقت",
            SupervisionDocumentKind.QualityReport => "تقرير لجنة الجودة",
            SupervisionDocumentKind.QuantitySurvey => "محضر الحصر الفعلي للكميات",
            SupervisionDocumentKind.PriceMatch => "مطابقة الكميات مع الكشوف",
            SupervisionDocumentKind.MaterialMatch => "مطابقة مواد المستودع للاستلام",
            SupervisionDocumentKind.ProvisionalAcceptance => "محضر الاستلام المؤقت",
            SupervisionDocumentKind.InvestmentHandover => "محضر تسليم أعمال للاستثمار",
            SupervisionDocumentKind.FinalCommittee => "قرار تشكيل لجنة الاستلام النهائي",
            SupervisionDocumentKind.FinalAcceptance => "محضر الاستلام النهائي",
            SupervisionDocumentKind.TechnicalOpeningCommittee => "قرار تشكيل لجنة الفض الفنية",
            SupervisionDocumentKind.FinancialOpeningCommittee => "قرار تشكيل لجنة الفض المالية",
            SupervisionDocumentKind.TenderSession => "محضر جلسة فض العروض",
            SupervisionDocumentKind.TenderAward => "كتاب اعتماد الترسية",
            SupervisionDocumentKind.AwardNotice => "إخطار بالترسية",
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
            SupervisionDocumentStatus.PendingSignatures => "بانتظار التواقيع",
            SupervisionDocumentStatus.Archived => "مؤرشفة",
            SupervisionDocumentStatus.Rejected => "مرفوضة",
            SupervisionDocumentStatus.Cancelled => "ملغاة",
            _ => v.ToString()
        };

        // ════════════════════ التواقيع والاستلام ════════════════════

        public static string Name(SupervisionSignerRole v) => v switch
        {
            SupervisionSignerRole.BranchHead => "رئيس الفرع",
            SupervisionSignerRole.ProjectManagement => "إدارة المشاريع",
            SupervisionSignerRole.QualityControl => "ضبط الجودة",
            SupervisionSignerRole.SurveyAndQuantities => "المساحة والكميات",
            SupervisionSignerRole.PricingAndStandards => "التسعير والمقاييس",
            SupervisionSignerRole.Warehouses => "المستودعات",
            SupervisionSignerRole.Finance => "المالية",
            SupervisionSignerRole.Contracts => "العقود",
            _ => v.ToString()
        };

        public static string Name(SupervisionApprovalDecision v) => v switch
        {
            SupervisionApprovalDecision.Pending => "بانتظار التوقيع",
            SupervisionApprovalDecision.Approved => "موافق",
            SupervisionApprovalDecision.ApprovedWithNotes => "موافق بملاحظات",
            SupervisionApprovalDecision.Rejected => "مرفوض",
            _ => v.ToString()
        };

        public static string Name(SupervisionAcceptanceResult v) => v switch
        {
            SupervisionAcceptanceResult.Accepted => "مقبول",
            SupervisionAcceptanceResult.AcceptedWithNotes => "مقبول بملاحظات",
            SupervisionAcceptanceResult.Rejected => "مرفوض",
            _ => v.ToString()
        };

        /// <summary>كما في بطاقة التقييم</summary>
        public static string Name(SupervisionEvaluationRecommendation v) => v switch
        {
            SupervisionEvaluationRecommendation.Continue => "الاستمرار بالتعاقد دون تحفظ",
            SupervisionEvaluationRecommendation.ContinueWithWarning => "الاستمرار مع توجيه إنذار وتحسين أداء",
            SupervisionEvaluationRecommendation.ReduceWorks => "تقليص حجم الأعمال",
            SupervisionEvaluationRecommendation.StopContracting => "إيقاف التعاقد مستقبلاً",
            _ => v.ToString()
        };

        public static string Name(SupervisionEvaluationGrade v) => v switch
        {
            SupervisionEvaluationGrade.Excellent => "ممتاز",
            SupervisionEvaluationGrade.VeryGood => "جيد جداً",
            SupervisionEvaluationGrade.Good => "جيد",
            SupervisionEvaluationGrade.Acceptable => "مقبول",
            SupervisionEvaluationGrade.Weak => "ضعيف",
            _ => v.ToString()
        };

        public static string Name(SupervisionCheckedReferences v) => v switch
        {
            SupervisionCheckedReferences.ContractAndAnnexes => "العقد وملحقاته",
            SupervisionCheckedReferences.DrawingsAndSpecs => "المخططات والمواصفات المعتمدة",
            SupervisionCheckedReferences.Boq => "جدول الكميات",
            SupervisionCheckedReferences.MaterialApprovals => "اعتمادات المواد وعينات التنفيذ",
            _ => v.ToString()
        };

        public static string Name(SupervisionCommitteeRole v) => v switch
        {
            SupervisionCommitteeRole.Chairman => "رئيس اللجنة",
            SupervisionCommitteeRole.Member => "عضو",
            SupervisionCommitteeRole.Organizer => "منظم الجلسات وعضو مراقب",
            SupervisionCommitteeRole.Complementary => "عضو متمم",
            _ => v.ToString()
        };

        public static string Name(SupervisionVisitType v) => v switch
        {
            SupervisionVisitType.Periodic => "دورية",
            SupervisionVisitType.Final => "نهائية",
            SupervisionVisitType.Emergency => "طارئة",
            SupervisionVisitType.Quality => "كشف لجنة الجودة",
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

        /// <param name="quality">في تقرير لجنة الجودة، حيث «غير مطابق» جزئي لأن فوقه «عدم مطابقة جسيمة»</param>
        public static string Name(SupervisionCheckResult v, bool quality = false) => v switch
        {
            SupervisionCheckResult.Conforming => "مطابق",
            SupervisionCheckResult.ConformingWithNotes => "مطابق مع ملاحظات",
            SupervisionCheckResult.NonConforming => quality ? "غير مطابق جزئياً" : "غير مطابق",
            SupervisionCheckResult.SevereNonConformity => "عدم مطابقة جسيمة أو حرجة",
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

        // ════════════════════ التعاقد ════════════════════

        public static string Name(SupervisionTenderPath v) => v switch
        {
            SupervisionTenderPath.Direct => "شراء مباشر أو تراضٍ",
            SupervisionTenderPath.Public => "مناقصة أو عروض أسعار بمغلفين",
            SupervisionTenderPath.MultiStage => "متعدد المراحل بثلاثة مغلفات",
            _ => v.ToString()
        };

        public static string Name(SupervisionTenderStatus v) => v switch
        {
            SupervisionTenderStatus.Draft => "مسودة طلب",
            SupervisionTenderStatus.Approved => "معتمدة للإعلان",
            SupervisionTenderStatus.Receiving => "استلام العروض",
            SupervisionTenderStatus.DocumentsOpening => "فتح الوثائق والتأهيل",
            SupervisionTenderStatus.TechnicalEvaluation => "التقييم الفني",
            SupervisionTenderStatus.ObjectionPeriod => "مهلة الاعتراض",
            SupervisionTenderStatus.FinancialOpening => "فتح المالي والتنسيب",
            SupervisionTenderStatus.Awarded => "مرساة بانتظار العقد",
            SupervisionTenderStatus.Contracted => "وُقّع عقدها",
            SupervisionTenderStatus.Failed => "فاشلة",
            SupervisionTenderStatus.Cancelled => "ملغاة",
            _ => v.ToString()
        };

        public static string Name(SupervisionTenderPhase v) => v switch
        {
            SupervisionTenderPhase.Documents => "الوثائق",
            SupervisionTenderPhase.Technical => "الفني",
            SupervisionTenderPhase.Financial => "المالي",
            _ => v.ToString()
        };

        public static string Name(SupervisionBidStatus v) => v switch
        {
            SupervisionBidStatus.Received => "مستلم",
            SupervisionBidStatus.Qualified => "مؤهل",
            SupervisionBidStatus.Excluded => "مستبعد",
            SupervisionBidStatus.TechnicallyPassed => "ناجح فنياً",
            SupervisionBidStatus.TechnicallyFailed => "راسب فنياً",
            SupervisionBidStatus.Awarded => "مرسى عليه",
            SupervisionBidStatus.Reserve => "احتياط",
            SupervisionBidStatus.NotAwarded => "غير فائز",
            SupervisionBidStatus.Withdrawn => "منسحب",
            _ => v.ToString()
        };

        public static string Name(SupervisionWaitingStep v) => v switch
        {
            SupervisionWaitingStep.Completion => "استكمال الطلب",
            SupervisionWaitingStep.Approval => "اعتماد الطلب",
            SupervisionWaitingStep.Announcement => "الإعلان",
            SupervisionWaitingStep.Opening => "بدء فتح العروض",
            SupervisionWaitingStep.Evaluation => "تقييم العروض ومحضر الجلسة",
            SupervisionWaitingStep.Complaints => "البت في التظلمات",
            SupervisionWaitingStep.FinancialOpening => "فتح المغلف المالي",
            SupervisionWaitingStep.Award => "كتاب الترسية",
            SupervisionWaitingStep.Notice => "إخطار الفائز",
            SupervisionWaitingStep.ContractCreation => "إنشاء العقد",
            SupervisionWaitingStep.ContractSigning => "توقيع العقد",
            SupervisionWaitingStep.Certification => "تصديق العقد",
            SupervisionWaitingStep.Commencement => "أمر المباشرة",
            SupervisionWaitingStep.Preparation => "إكمال الوثيقة وإرسالها",
            SupervisionWaitingStep.Signature => "التوقيع",
            _ => v.ToString()
        };

        public static string Name(SupervisionChangeRequester v) => v switch
        {
            SupervisionChangeRequester.Owner => "الجهة المالكة",
            SupervisionChangeRequester.Contractor => "المقاول",
            SupervisionChangeRequester.Supervision => "جهاز الإشراف",
            _ => v.ToString()
        };

        public static string Name(SupervisionWarningReason v) => v switch
        {
            SupervisionWarningReason.ExecutionDelay => "التأخر في برامج التوريد والتنفيذ",
            SupervisionWarningReason.Specifications => "عدم مطابقة المواصفات الفنية",
            SupervisionWarningReason.Documents => "التقصير في تقديم الوثائق التعاقدية",
            SupervisionWarningReason.GuaranteeExtension => "التأخر في تمديد الضمانات المصرفية",
            _ => v.ToString()
        };

        public static string Name(SupervisionDeadlineKind v) => v switch
        {
            SupervisionDeadlineKind.BidsOpening => "نهاية التقديم وفتح المظاريف",
            SupervisionDeadlineKind.ObjectionEnd => "نهاية مهلة الاعتراض",
            SupervisionDeadlineKind.WinnerDeadline => "مهلة الفائز لاستكمال التعاقد",
            SupervisionDeadlineKind.OffersValidity => "نهاية التزام العارضين بعروضهم",
            SupervisionDeadlineKind.CommitteeValidity => "نهاية مدة لجنة الفض",
            SupervisionDeadlineKind.GuaranteeExpiry => "انتهاء كفالة",
            SupervisionDeadlineKind.WarningEnd => "نهاية مهلة إنذار مقاول",
            _ => v.ToString()
        };

        public static string Name(SupervisionTenderClosingCause v) => v switch
        {
            SupervisionTenderClosingCause.NoBids => "لم يصل عرض",
            SupervisionTenderClosingCause.SingleBid => "عرض وحيد",
            SupervisionTenderClosingCause.AllExcluded => "لم ينجح أي عرض",
            SupervisionTenderClosingCause.PricesTooHigh => "الأسعار أعلى من المقبول",
            SupervisionTenderClosingCause.NotNeeded => "المصلحة العامة أو انتفاء الحاجة",
            SupervisionTenderClosingCause.Other => "سبب آخر",
            _ => v.ToString()
        };

        public static string Name(SupervisionComplaintDecision v) => v switch
        {
            SupervisionComplaintDecision.Pending => "قيد الدراسة",
            SupervisionComplaintDecision.Accepted => "مقبول",
            SupervisionComplaintDecision.Rejected => "مرفوض",
            _ => v.ToString()
        };

        public static string Name(SupervisionChecklist v) => v switch
        {
            SupervisionChecklist.ContractorRequirements => "بطاقة التحقق من متطلبات المقاول",
            SupervisionChecklist.ContractSigning => "بطاقة التحقق قبل توقيع العقد",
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
