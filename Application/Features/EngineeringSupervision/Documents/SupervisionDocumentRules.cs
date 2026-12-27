using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// قواعد الوثائق: أنواعها وترقيمها وصلاحيات كل نوع وما يلزم نموذجها. دورتها (مرحلة العقد والإرسال والأرشفة والتراجع) في
    /// SupervisionDocumentRules.Lifecycle.cs، وتواقيعها في SupervisionSigningRules.
    /// </summary>
    public static partial class SupervisionDocumentRules
    {
        public const int MaxPeople = 20;
        public const int MaxMembers = 30;
        public const string NoScan = "ارفع صورة الوثيقة الموقّعة أولاً (نوع المرفق «صورة الوثيقة الموقّعة»)";
        public const string SourceMissing = "حدّد مصدر الوثيقة: من الإدارة أو وارد من الفرع التنفيذي";

        /// <summary>أنواع برأسها فقط (وأعضاء لجنتها) تُدار من صفحة الوثائق؛ ولما له تفاصيل صفحته</summary>
        public static bool IsGeneral(SupervisionDocumentKind kind) => IsCommittee(kind) || IsMilestone(kind) || NeedsSummary(kind) || kind == SupervisionDocumentKind.SiteReceipt;

        /// <summary>قرار تشكيل لجنة: رئيس واحد وأعضاء</summary>
        public static bool IsCommittee(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.ExecutionCommittee or SupervisionDocumentKind.ProvisionalCommittee or SupervisionDocumentKind.FinalCommittee;

        /// <summary>أعضاء اللجنة يُكتبون عليها: قرارات التشكيل، ولجنتا الجودة والمساحة (لا قرار يشكّلهما في نماذجهم)</summary>
        public static bool HasMembers(SupervisionDocumentKind kind) =>
            IsCommittee(kind) || kind is SupervisionDocumentKind.QualityReport or SupervisionDocumentKind.QuantitySurvey;

        /// <summary>محضر حصر كميات: المرحلي أو النهائي، والحصر الفعلي للاستلام</summary>
        public static readonly SupervisionDocumentKind[] QuantityKinds = [SupervisionDocumentKind.QuantityReport, SupervisionDocumentKind.QuantitySurvey];

        /// <summary>مطابقة مواد: الدورية، ومطابقة الاستلام</summary>
        public static readonly SupervisionDocumentKind[] MaterialKinds = [SupervisionDocumentKind.MaterialReport, SupervisionDocumentKind.MaterialMatch];

        /// <summary>ورقة أرشيف لا حقول لها: ملخصها هو ما يُبحث به عنها</summary>
        public static bool NeedsSummary(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.AreaBook or SupervisionDocumentKind.DailyReport or SupervisionDocumentKind.MeetingMinutes or SupervisionDocumentKind.OtherPaper;

        /// <summary>ورقة يغيّر تاريخها المؤثر حالة العقد (ومحضرا الاستلام مثلها، وتاريخهما يوم الكشف)</summary>
        public static bool IsMilestone(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.Commencement or SupervisionDocumentKind.EndOfWorks;

        /// <summary>تخص عقداً بعينه؛ ولجنة التنفيذ واستلام الموقع من المالك وورق الأرشيف قد تخص المشروع كله (قيد CHECK)</summary>
        public static bool NeedsContract(SupervisionDocumentKind kind) =>
            !NeedsSummary(kind) && kind is not (SupervisionDocumentKind.ExecutionCommittee or SupervisionDocumentKind.SiteReceipt);

        /// <summary>موقّع ولو انتهى أمره؛ لا ورق ميداني لعقد لم يُوقَّع أو أُلغي قبل المباشرة</summary>
        public static bool IsSigned(SupervisionContractStatus status) =>
            status is not (SupervisionContractStatus.Preparing or SupervisionContractStatus.Cancelled);

        // ════════════════════ الترقيم ════════════════════

        /// <summary>رمز النموذج الورقي (PC_06_01 بحسب تسلسلهم: نموذج قرار اللجنة النهائية لم يصل)</summary>
        public static string? PaperCode(SupervisionDocumentKind kind) => kind switch
        {
            SupervisionDocumentKind.ExecutionCommittee => "P_01",
            SupervisionDocumentKind.SiteReceipt => "P_02_01",
            SupervisionDocumentKind.Commencement => "P_02_02",
            SupervisionDocumentKind.FieldVisit => "P_03",
            SupervisionDocumentKind.QuantityReport => "P_04",
            SupervisionDocumentKind.MaterialReport => "P_05",
            SupervisionDocumentKind.EndOfWorks => "P_06",
            SupervisionDocumentKind.AreaBook => "F_01",
            SupervisionDocumentKind.ProvisionalCommittee => "PC_01_01",
            SupervisionDocumentKind.ProvisionalAcceptance => "PC_01_02",
            SupervisionDocumentKind.QualityReport => "PC_02_02",
            SupervisionDocumentKind.QuantitySurvey => "PC_03_02",
            SupervisionDocumentKind.PriceMatch => "PC_04_01",
            SupervisionDocumentKind.MaterialMatch => "PC_04_02",
            SupervisionDocumentKind.InvestmentHandover => "PC_05",
            SupervisionDocumentKind.FinalCommittee => "PC_06_01",
            SupervisionDocumentKind.FinalAcceptance => "PC_06_02",
            _ => null
        };

        /// <summary>رقم النظام: رمز النموذج بلا شرطات، ثم السنة، ثم التسلسل (P0202-26-0001)</summary>
        public static string Number(SupervisionDocumentKind kind, int year, int number)
        {
            var prefix = PaperCode(kind)?.Replace("_", string.Empty) ?? kind switch
            {
                SupervisionDocumentKind.DailyReport => "DR",
                SupervisionDocumentKind.MeetingMinutes => "MM",
                SupervisionDocumentKind.PenaltyLetter => "PN",
                SupervisionDocumentKind.ContractorEvaluation => "EV",
                _ => "DOC"
            };
            return $"{prefix}-{year % 100:D2}-{number:D4}";
        }

        // ════════════════════ الصلاحيات ════════════════════

        public static SupervisionDocumentPermissions PermissionsOf(SupervisionDocumentKind kind) => kind switch
        {
            SupervisionDocumentKind.FieldVisit => new(SupervisionPermissions.ViewVisits, SupervisionPermissions.CreateVisit,
                SupervisionPermissions.EditVisit, SupervisionPermissions.DeleteVisit),
            SupervisionDocumentKind.QuantityReport or SupervisionDocumentKind.QuantitySurvey => new(SupervisionPermissions.ViewQuantities,
                SupervisionPermissions.CreateQuantityReport, SupervisionPermissions.EditQuantityReport, SupervisionPermissions.DeleteQuantityReport),
            SupervisionDocumentKind.MaterialReport or SupervisionDocumentKind.MaterialMatch => new(SupervisionPermissions.ViewMaterials,
                SupervisionPermissions.CreateMaterialReport, SupervisionPermissions.EditMaterialReport, SupervisionPermissions.DeleteMaterialReport),
            SupervisionDocumentKind.QualityReport => new(SupervisionPermissions.ViewQualityReports, SupervisionPermissions.CreateQualityReport,
                SupervisionPermissions.EditQualityReport, SupervisionPermissions.DeleteQualityReport),
            SupervisionDocumentKind.PriceMatch => new(SupervisionPermissions.ViewPriceMatches, SupervisionPermissions.CreatePriceMatch,
                SupervisionPermissions.EditPriceMatch, SupervisionPermissions.DeletePriceMatch),
            SupervisionDocumentKind.ProvisionalAcceptance or SupervisionDocumentKind.FinalAcceptance or SupervisionDocumentKind.InvestmentHandover => new(
                SupervisionPermissions.ViewAcceptances, SupervisionPermissions.CreateAcceptance, SupervisionPermissions.EditAcceptance, SupervisionPermissions.DeleteAcceptance),
            SupervisionDocumentKind.PenaltyLetter => new(SupervisionPermissions.ViewPenalties, SupervisionPermissions.CreatePenalty,
                SupervisionPermissions.EditPenalty, SupervisionPermissions.DeletePenalty),
            SupervisionDocumentKind.ContractorEvaluation => new(SupervisionPermissions.ViewEvaluations, SupervisionPermissions.CreateEvaluation,
                SupervisionPermissions.EditEvaluation, SupervisionPermissions.DeleteEvaluation),
            _ => new(SupervisionPermissions.ViewDocuments, SupervisionPermissions.CreateDocument,
                SupervisionPermissions.EditDocument, SupervisionPermissions.DeleteDocument)
        };

        /// <summary>زيارة اسمه عليها وله إدخال نتائج زياراته: يراها ويُدخل نتائجها ومرفقاتها بلا صلاحيات الزيارات العامة</summary>
        public static bool IsOwnVisit(SupervisionDocumentKind kind, bool isMine, Viewer viewer) =>
            kind == SupervisionDocumentKind.FieldVisit && isMine && viewer.Has(SupervisionPermissions.EnterVisitResults);

        /// <param name="isSigner">من موقّعيها أو من أعضاء لجنتها: يراها ولو لم يملك صلاحية عرض نوعها</param>
        public static bool CanView(SupervisionDocumentKind kind, bool isMine, bool isSigner, Viewer viewer) =>
            viewer.Has(PermissionsOf(kind).View) || IsOwnVisit(kind, isMine, viewer) || isSigner;

        /// <summary>الأنواع التي يراها في قائمة الوثائق</summary>
        public static List<SupervisionDocumentKind> VisibleKinds(Viewer viewer) =>
            Enum.GetValues<SupervisionDocumentKind>().Where(k => viewer.Has(PermissionsOf(k).View)).ToList();

        // ════════════════════ النموذج ════════════════════

        /// <summary>أول ما ينقص نموذج وثيقة عامة حسب نوعها (null = مكتمل)</summary>
        public static string? FormProblem(SupervisionDocumentKind kind, SupervisionDocumentFormDto dto, bool hasContract, DateTime today)
        {
            if (NeedsContract(kind) && !hasContract) return "اختر العقد الذي تخصه الوثيقة";
            // خطأ في كتابة السنة لا يصل إلى مواعيد العقد؛ وما دونه يُقبل ويُنبَّه عليه
            if (dto.EffectiveDate > today.AddYears(1) || dto.SiteHandoverDate > today.AddYears(1)) return "التاريخ المكتوب بعد أكثر من سنة — راجعه";
            if (IsCommittee(kind)) return MembersProblem(dto.Members);
            switch (kind)
            {
                case SupervisionDocumentKind.SiteReceipt when dto.SiteHandoverDate == null:
                    return "تاريخ استلام الموقع مطلوب";
                case SupervisionDocumentKind.Commencement when dto.EffectiveDate == null:
                    return "تاريخ المباشرة المعتمد مطلوب — منه تبدأ مدة العقد";
                case SupervisionDocumentKind.EndOfWorks when dto.EffectiveDate == null:
                    return "تاريخ انتهاء الأعمال الفعلي مطلوب";
                case SupervisionDocumentKind.EndOfWorks when dto.EffectiveDate?.Date > today:
                    return "تاريخ انتهاء الأعمال لا يكون في المستقبل";
                default:
                    return NeedsSummary(kind) && string.IsNullOrWhiteSpace(dto.Summary) ? "اكتب ملخص الوثيقة — به يُبحث عنها في الأرشيف" : null;
            }
        }

        /// <summary>لكل لجنة أعضاء ورئيس واحد</summary>
        public static string? MembersProblem(IReadOnlyCollection<SupervisionCommitteeMemberFormDto>? members)
        {
            var chairmen = members?.Count(m => m.Role == (int)SupervisionCommitteeRole.Chairman) ?? 0;
            return chairmen == 1 ? null
                : chairmen > 1 ? "للجنة رئيس واحد — صحّح أدوار الأعضاء"
                : "أضف أعضاء اللجنة وحدّد رئيسها";
        }
    }
}
