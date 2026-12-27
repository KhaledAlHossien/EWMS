using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// قواعد الوثائق: أنواعها وترقيمها وصلاحيات كل نوع وما يمنع أرشفتها. النظام لا يرفض ورقة حدثت في الواقع لأن تواريخها
    /// غريبة: يؤرشفها وينبّه (WarningsAsync في SupervisionDocumentSupport).
    /// </summary>
    public static class SupervisionDocumentRules
    {
        public const int MaxPeople = 20;
        public const int MaxMembers = 30;
        public const string NoScan = "ارفع صورة الوثيقة الموقّعة أولاً (نوع المرفق «صورة الوثيقة الموقّعة»)";
        public const string SourceMissing = "حدّد مصدر الوثيقة: من الإدارة أو وارد من الفرع التنفيذي";

        /// <summary>أنواع برأسها فقط تُدار من صفحة الوثائق؛ وللزيارة والحصر والمواد صفحاتها</summary>
        public static bool IsGeneral(SupervisionDocumentKind kind) =>
            Enum.IsDefined(kind) && kind is not (SupervisionDocumentKind.FieldVisit or SupervisionDocumentKind.QuantityReport or SupervisionDocumentKind.MaterialReport);

        /// <summary>ورقة أرشيف لا حقول لها: ملخصها هو ما يُبحث به عنها</summary>
        public static bool NeedsSummary(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.AreaBook or SupervisionDocumentKind.DailyReport or SupervisionDocumentKind.MeetingMinutes or SupervisionDocumentKind.OtherPaper;

        /// <summary>وثيقة تغيّر حالة العقد</summary>
        public static bool IsMilestone(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.Commencement or SupervisionDocumentKind.EndOfWorks;

        /// <summary>تخص عقداً بعينه؛ ولجنة التنفيذ واستلام الموقع من المالك وورق الأرشيف قد تخص المشروع كله (قيد CHECK)</summary>
        public static bool NeedsContract(SupervisionDocumentKind kind) => IsMilestone(kind) || !IsGeneral(kind);

        /// <summary>موقّع ولو انتهى أمره؛ لا ورق ميداني لعقد لم يُوقَّع أو أُلغي قبل المباشرة</summary>
        public static bool IsSigned(SupervisionContractStatus status) =>
            status is not (SupervisionContractStatus.Preparing or SupervisionContractStatus.Cancelled);

        // ════════════════════ الترقيم ════════════════════

        /// <summary>رمز النموذج الورقي</summary>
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
            _ => null
        };

        /// <summary>رقم النظام: رمز النموذج بلا شرطات، ثم السنة، ثم التسلسل (P0202-26-0001)</summary>
        public static string Number(SupervisionDocumentKind kind, int year, int number)
        {
            var prefix = PaperCode(kind)?.Replace("_", string.Empty) ?? kind switch
            {
                SupervisionDocumentKind.DailyReport => "DR",
                SupervisionDocumentKind.MeetingMinutes => "MM",
                _ => "DOC"
            };
            return $"{prefix}-{year % 100:D2}-{number:D4}";
        }

        // ════════════════════ الصلاحيات ════════════════════

        public static SupervisionDocumentPermissions PermissionsOf(SupervisionDocumentKind kind) => kind switch
        {
            SupervisionDocumentKind.FieldVisit => new(SupervisionPermissions.ViewVisits, SupervisionPermissions.CreateVisit,
                SupervisionPermissions.EditVisit, SupervisionPermissions.DeleteVisit),
            SupervisionDocumentKind.QuantityReport => new(SupervisionPermissions.ViewQuantities, SupervisionPermissions.CreateQuantityReport,
                SupervisionPermissions.EditQuantityReport, SupervisionPermissions.DeleteQuantityReport),
            SupervisionDocumentKind.MaterialReport => new(SupervisionPermissions.ViewMaterials, SupervisionPermissions.CreateMaterialReport,
                SupervisionPermissions.EditMaterialReport, SupervisionPermissions.DeleteMaterialReport),
            _ => new(SupervisionPermissions.ViewDocuments, SupervisionPermissions.CreateDocument,
                SupervisionPermissions.EditDocument, SupervisionPermissions.DeleteDocument)
        };

        /// <summary>زيارة اسمه عليها وله إدخال نتائج زياراته: يراها ويُدخل نتائجها ومرفقاتها بلا صلاحيات الزيارات العامة</summary>
        public static bool IsOwnVisit(SupervisionDocumentKind kind, bool isMine, Viewer viewer) =>
            kind == SupervisionDocumentKind.FieldVisit && isMine && viewer.Has(SupervisionPermissions.EnterVisitResults);

        public static bool CanView(SupervisionDocumentKind kind, bool isMine, Viewer viewer) =>
            viewer.Has(PermissionsOf(kind).View) || IsOwnVisit(kind, isMine, viewer);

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
            switch (kind)
            {
                case SupervisionDocumentKind.ExecutionCommittee:
                    var chairmen = dto.Members?.Count(m => m.Role == (int)SupervisionCommitteeRole.Chairman) ?? 0;
                    return chairmen == 1 ? null
                        : chairmen > 1 ? "للجنة رئيس واحد — صحّح أدوار الأعضاء"
                        : "أضف أعضاء اللجنة وحدّد رئيسها";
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

        // ════════════════════ الأرشفة ════════════════════

        /// <summary>ما يمنع أرشفة المسودة (null = لا مانع): لعلم الـ DTO ولمعالج الأرشفة معاً</summary>
        public static string? ArchiveProblem(SupervisionDocumentKind kind, bool hasScan, bool resultsEntered,
            SupervisionContractStatus? contract, DateTime? commencement, DateTime? effective)
        {
            if (kind == SupervisionDocumentKind.FieldVisit && !resultsEntered) return "أدخل نتائج الزيارة أولاً";
            if (!hasScan) return NoScan;
            switch (kind)
            {
                case SupervisionDocumentKind.Commencement when contract != SupervisionContractStatus.AwaitingCommencement:
                    return contract switch
                    {
                        SupervisionContractStatus.Preparing => "العقد قيد الإعداد — سجّل توقيعه وتصديقه أولاً",
                        SupervisionContractStatus.AwaitingCertification => "العقد بانتظار التصديق — سجّل تصديقه أولاً",
                        SupervisionContractStatus.Cancelled or SupervisionContractStatus.Terminated => $"العقد {SupervisionRules.Name(contract.Value)} — لا تُسجَّل مباشرته",
                        _ => "سُجّلت مباشرة هذا العقد بوثيقة أخرى"
                    };
                case SupervisionDocumentKind.EndOfWorks when contract != SupervisionContractStatus.Running:
                    return contract is SupervisionContractStatus.Preparing or SupervisionContractStatus.AwaitingCertification or SupervisionContractStatus.AwaitingCommencement
                        ? "لم تُسجَّل مباشرة هذا العقد — أرشف أمر المباشرة أولاً"
                        : $"العقد {SupervisionRules.Name(contract!.Value)} — كتاب الانتهاء لعقد قيد التنفيذ";
                case SupervisionDocumentKind.EndOfWorks when effective < commencement:
                    return $"تاريخ انتهاء الأعمال قبل تاريخ المباشرة ({commencement:yyyy/MM/dd}) — صحّحه";
                case SupervisionDocumentKind.QuantityReport when commencement == null:
                    return "لم تُسجَّل مباشرة هذا العقد — أرشف أمر المباشرة أولاً";
                default:
                    return null;
            }
        }

        /// <summary>
        /// ما يمنع إعادة وثيقة إلى مسودة (null = لا مانع): أثر المباشرة والانتهاء يُتراجع عنه ما لم يُبنَ عليه ما بعده.
        /// وزيارة أُلغيت تعود مخططة.
        /// </summary>
        public static string? ReturnProblem(SupervisionDocumentKind kind, SupervisionDocumentStatus status, SupervisionContractStatus? contract)
        {
            if (status == SupervisionDocumentStatus.Draft) return "الوثيقة مسودة أصلاً";
            if (status == SupervisionDocumentStatus.Cancelled) return null;
            return (kind, contract) switch
            {
                (SupervisionDocumentKind.Commencement, SupervisionContractStatus.WorksEnded) => "سُجّل انتهاء أعمال العقد — أعد كتاب الانتهاء إلى مسودة أولاً",
                (SupervisionDocumentKind.Commencement, not SupervisionContractStatus.Running)
                    or (SupervisionDocumentKind.EndOfWorks, not SupervisionContractStatus.WorksEnded) => $"العقد {SupervisionRules.Name(contract!.Value)} — لا يُتراجع عن الوثيقة",
                _ => null
            };
        }
    }
}
