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

        public const string ViewActivityLog = "ViewSupervisionActivityLog";
    }
}
