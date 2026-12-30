namespace Application.Features.EngineeringSupervision
{
    /// <summary>أسماء صلاحيات الإشراف التي تفحصها الـ handlers (تعريفها ووصفها في AppPermissions.All)</summary>
    public static class SupervisionPermissions
    {
        public const string EditSettings = "EditSupervisionSettings";

        public const string EditExecutingBranch = "EditSupervisionExecutingBranch";
        public const string DeleteExecutingBranch = "DeleteSupervisionExecutingBranch";

        public const string ViewContractors = "ViewSupervisionContractors";
        public const string EditContractor = "EditSupervisionContractor";
        public const string DeleteContractor = "DeleteSupervisionContractor";
        public const string ChangeContractorStatus = "ChangeSupervisionContractorStatus";

        public const string ViewStudyFiles = "ViewSupervisionStudyFiles";
        public const string ViewProjects = "ViewSupervisionProjects";
        /// <summary>فتح مشروع إشراف — وحاملوها يُشعَرون بتسليم الدراسات</summary>
        public const string CreateProject = "CreateSupervisionProject";
        /// <summary>تعديل المشروع — وحاملوها تصلهم تنبيهات مشروع بلا متابع</summary>
        public const string EditProject = "EditSupervisionProject";
        public const string DeleteProject = "DeleteSupervisionProject";
        public const string ChangeProjectStatus = "ChangeSupervisionProjectStatus";

        public const string ViewBoqs = "ViewSupervisionBoqs";
        public const string ViewEstimatedPrices = "ViewSupervisionEstimatedPrices";
        public const string ImportBoq = "ImportSupervisionBoq";
        public const string DeleteBoq = "DeleteSupervisionBoq";
        public const string ExportBoq = "ExportSupervisionBoq";

        public const string ViewContracts = "ViewSupervisionContracts";
        public const string CreateContract = "CreateSupervisionContract";
        public const string EditContract = "EditSupervisionContract";
        public const string DeleteContract = "DeleteSupervisionContract";
        public const string SignContract = "SignSupervisionContract";
        public const string CloseContract = "CloseSupervisionContract";

        public const string ViewGuarantees = "ViewSupervisionGuarantees";
        public const string CreateGuarantee = "CreateSupervisionGuarantee";
        /// <summary>تعديل الكفالة — وحاملوها يصلهم تنبيه انتهائها حين لا متابع للمشروع</summary>
        public const string EditGuarantee = "EditSupervisionGuarantee";
        public const string DeleteGuarantee = "DeleteSupervisionGuarantee";
        public const string DecideGuarantee = "DecideSupervisionGuarantee";

        public const string ViewDocuments = "ViewSupervisionDocuments";
        public const string CreateDocument = "CreateSupervisionDocument";
        public const string EditDocument = "EditSupervisionDocument";
        public const string DeleteDocument = "DeleteSupervisionDocument";
        /// <summary>أرشفة أي وثيقة يراها وإعادتها إلى مسودة (مع صلاحية عرض نوعها)</summary>
        public const string ArchiveDocument = "ArchiveSupervisionDocument";

        public const string ViewVisits = "ViewSupervisionVisits";
        public const string CreateVisit = "CreateSupervisionVisit";
        /// <summary>تعديل الزيارات — وحاملوها تصلهم تنبيهات الزيارات والملاحظات في مشروع بلا متابع</summary>
        public const string EditVisit = "EditSupervisionVisit";
        public const string DeleteVisit = "DeleteSupervisionVisit";
        /// <summary>زياراته وحدها: عرضها وإدخال نتائجها ومرفقاتها</summary>
        public const string EnterVisitResults = "EnterSupervisionVisitResults";

        public const string ViewQuantities = "ViewSupervisionQuantities";
        public const string CreateQuantityReport = "CreateSupervisionQuantityReport";
        public const string EditQuantityReport = "EditSupervisionQuantityReport";
        public const string DeleteQuantityReport = "DeleteSupervisionQuantityReport";

        public const string ViewMaterials = "ViewSupervisionMaterials";
        public const string CreateMaterialReport = "CreateSupervisionMaterialReport";
        public const string EditMaterialReport = "EditSupervisionMaterialReport";
        public const string DeleteMaterialReport = "DeleteSupervisionMaterialReport";

        // وثائق الاستلام وما بعده
        public const string ViewQualityReports = "ViewSupervisionQualityReports";
        public const string CreateQualityReport = "CreateSupervisionQualityReport";
        public const string EditQualityReport = "EditSupervisionQualityReport";
        public const string DeleteQualityReport = "DeleteSupervisionQualityReport";

        public const string ViewPriceMatches = "ViewSupervisionPriceMatches";
        public const string CreatePriceMatch = "CreateSupervisionPriceMatch";
        public const string EditPriceMatch = "EditSupervisionPriceMatch";
        public const string DeletePriceMatch = "DeleteSupervisionPriceMatch";

        public const string ViewAcceptances = "ViewSupervisionAcceptances";
        public const string CreateAcceptance = "CreateSupervisionAcceptance";
        public const string EditAcceptance = "EditSupervisionAcceptance";
        public const string DeleteAcceptance = "DeleteSupervisionAcceptance";

        public const string ViewChanges = "ViewSupervisionContractChanges";
        /// <summary>إعداد أمر التغيير وملحقه — وحاملوها يُشعَرون باعتماد أمر ينتظر ملحقه</summary>
        public const string CreateChange = "CreateSupervisionContractChange";
        public const string EditChange = "EditSupervisionContractChange";
        public const string DeleteChange = "DeleteSupervisionContractChange";

        public const string ViewWarnings = "ViewSupervisionWarnings";
        /// <summary>إعداد الإنذار — وحاملوها يُشعَرون ببلوغ غرامة عقد سقفها</summary>
        public const string CreateWarning = "CreateSupervisionWarning";
        public const string EditWarning = "EditSupervisionWarning";
        public const string DeleteWarning = "DeleteSupervisionWarning";

        public const string ViewPenalties = "ViewSupervisionPenalties";
        /// <summary>إعداد كتاب الغرامة — وحاملوها يُشعَرون بانتهاء أعمال متأخر</summary>
        public const string CreatePenalty = "CreateSupervisionPenalty";
        public const string EditPenalty = "EditSupervisionPenalty";
        public const string DeletePenalty = "DeleteSupervisionPenalty";

        public const string ViewEvaluations = "ViewSupervisionEvaluations";
        public const string CreateEvaluation = "CreateSupervisionEvaluation";
        public const string EditEvaluation = "EditSupervisionEvaluation";
        public const string DeleteEvaluation = "DeleteSupervisionEvaluation";

        // التعاقد: الطلب واعتماده وإعلانه، ثم العروض وتقييمها، ثم المحاضر والترسية
        public const string ViewTenders = "ViewSupervisionTenders";
        public const string CreateTender = "CreateSupervisionTender";
        /// <summary>تعديل مسودة العملية ومرفقاتها — وحاملوها يصلهم سير العملية ومهلها حين لا متابع للمشروع</summary>
        public const string EditTender = "EditSupervisionTender";
        public const string DeleteTender = "DeleteSupervisionTender";
        public const string ApproveTender = "ApproveSupervisionTender";
        public const string AnnounceTender = "AnnounceSupervisionTender";
        public const string CloseTender = "CloseSupervisionTender";
        public const string ViewTenderSecretValue = "ViewSupervisionTenderSecretValue";
        public const string SetTenderSecretValue = "SetSupervisionTenderSecretValue";
        public const string ReceiveBid = "ReceiveSupervisionBid";
        public const string EvaluateBid = "EvaluateSupervisionBid";
        public const string EnterBidPrices = "EnterSupervisionBidPrices";
        public const string CreateTenderSession = "CreateSupervisionTenderSession";
        public const string EditTenderSession = "EditSupervisionTenderSession";
        public const string DeleteTenderSession = "DeleteSupervisionTenderSession";
        public const string CreateTenderAward = "CreateSupervisionTenderAward";
        public const string EditTenderAward = "EditSupervisionTenderAward";
        public const string DeleteTenderAward = "DeleteSupervisionTenderAward";
        public const string RecordComplaint = "RecordSupervisionComplaint";
        public const string DecideComplaint = "DecideSupervisionComplaint";

        // التوقيع الإلكتروني: صلاحية لكل منصب، وواحدة لأعضاء اللجان (كلٌّ على سطره وحده)
        public const string SignAsBranchHead = "SignSupervisionAsBranchHead";
        public const string SignAsProjectManagement = "SignSupervisionAsProjectManagement";
        public const string SignAsQualityControl = "SignSupervisionAsQualityControl";
        public const string SignAsSurvey = "SignSupervisionAsSurvey";
        public const string SignAsPricing = "SignSupervisionAsPricing";
        public const string SignAsWarehouses = "SignSupervisionAsWarehouses";
        public const string SignAsFinance = "SignSupervisionAsFinance";
        public const string SignAsContracts = "SignSupervisionAsContracts";
        public const string SignAsMember = "SignSupervisionAsMember";

        public const string ViewContractingDashboard = "ViewSupervisionContractingDashboard";
        public const string ViewIndicators = "ViewSupervisionIndicators";

        public const string ViewActivityLog = "ViewSupervisionActivityLog";
    }
}
